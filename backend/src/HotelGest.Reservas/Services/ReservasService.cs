using System.Data;
using System.Text.Json;
using HotelGest.Core.Contracts;
using HotelGest.Core.Data;
using HotelGest.Core.Events;
using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Dtos;
using HotelGest.Reservas.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace HotelGest.Reservas.Services;

public sealed class ReservasService : IReservasIntegracao
{
    private static readonly Dictionary<string, HashSet<string>> TransicoesReserva = new()
    {
        ["pendente"] = ["confirmada", "cancelada"],
        ["confirmada"] = ["em_curso", "cancelada", "no_show"],
        ["em_curso"] = ["concluida"],
        ["cancelada"] = [],
        ["no_show"] = [],
        ["concluida"] = [],
    };

    private readonly ReservasDbContext _db;
    private readonly ConfigService _cfg;
    private readonly PrecoService _preco;
    private readonly DisponibilidadeService _disp;
    private readonly AuditService _audit;
    private readonly IConsumosAdapter _consumos;
    private readonly IEventBus _eventBus;
    private readonly INotificationService _notif;

    public ReservasService(
        ReservasDbContext db,
        ConfigService cfg,
        PrecoService preco,
        DisponibilidadeService disp,
        AuditService audit,
        IConsumosAdapter consumos,
        IEventBus eventBus,
        INotificationService notif)
    {
        _db = db;
        _cfg = cfg;
        _preco = preco;
        _disp = disp;
        _audit = audit;
        _consumos = consumos;
        _eventBus = eventBus;
        _notif = notif;
    }

    private static void ValidarTransicao(string atual, string novo)
    {
        if (!TransicoesReserva.TryGetValue(atual, out var permitidos) || !permitidos.Contains(novo))
            throw new DomainException(400, $"Transição de estado inválida: '{atual}' -> '{novo}'.");
    }

    private static TimeOnly ParseHora(string s)
    {
        var p = s.Trim().Split(':');
        return new TimeOnly(int.Parse(p[0]), p.Length > 1 ? int.Parse(p[1]) : 0);
    }

    public Task<string> GerarCodigoReservaAsync(int ano, CancellationToken ct = default)
        => GerarCodigoSequencialAsync("PSH", ano, ct);

    public async Task<string> GerarCodigoSequencialAsync(string prefixo, int ano, CancellationToken ct = default)
    {
        var prefNorm = prefixo.Trim().ToUpperInvariant();
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        var currentTx = _db.Database.CurrentTransaction?.GetDbTransaction();
        if (currentTx is not null)
            cmd.Transaction = currentTx;

        cmd.CommandText = $"""
            UPDATE [{DbSchemas.Reservas}].[contador_codigo]
            SET [ultimo] = [ultimo] + 1
            OUTPUT inserted.[ultimo]
            WHERE [prefixo] = @prefixo AND [ano] = @ano;
            """;
        var pPref = cmd.CreateParameter();
        pPref.ParameterName = "@prefixo";
        pPref.Value = prefNorm;
        cmd.Parameters.Add(pPref);

        var pAno = cmd.CreateParameter();
        pAno.ParameterName = "@ano";
        pAno.Value = ano;
        cmd.Parameters.Add(pAno);

        var scalar = await cmd.ExecuteScalarAsync(ct);
        if (scalar is int novoSeq)
            return $"{prefNorm}-{ano}-{novoSeq:D4}";

        await using var initCmd = conn.CreateCommand();
        if (currentTx is not null)
            initCmd.Transaction = currentTx;
        initCmd.CommandText = $"""
            MERGE [{DbSchemas.Reservas}].[contador_codigo] WITH (HOLDLOCK) AS t
            USING (SELECT @prefixo AS prefixo, @ano AS ano) AS s ON t.[prefixo] = s.prefixo AND t.[ano] = s.ano
            WHEN MATCHED THEN
                UPDATE SET [ultimo] = t.[ultimo] + 1
            WHEN NOT MATCHED THEN
                INSERT ([prefixo], [ano], [ultimo]) VALUES (@prefixo, @ano, 1)
            OUTPUT inserted.[ultimo];
            """;
        var pPref2 = initCmd.CreateParameter();
        pPref2.ParameterName = "@prefixo";
        pPref2.Value = prefNorm;
        initCmd.Parameters.Add(pPref2);

        var pAno2 = initCmd.CreateParameter();
        pAno2.ParameterName = "@ano";
        pAno2.Value = ano;
        initCmd.Parameters.Add(pAno2);

        var merged = Convert.ToInt32(await initCmd.ExecuteScalarAsync(ct));
        return $"{prefNorm}-{ano}-{merged:D4}";
    }

    public async Task<string> GerarNumeroComprovativoAsync(int ano, CancellationToken ct = default)
    {
        var prefixo = $"REC-{ano}-";
        var ultimo = await _db.Pagamentos
            .AsNoTracking()
            .Where(p => p.NumeroComprovativo != null && p.NumeroComprovativo.StartsWith(prefixo))
            .OrderByDescending(p => p.NumeroComprovativo)
            .Select(p => p.NumeroComprovativo)
            .FirstOrDefaultAsync(ct);

        var seq = 1;
        if (ultimo is not null && int.TryParse(ultimo.Split('-').LastOrDefault(), out var n))
            seq = n + 1;
        return $"{prefixo}{seq:D4}";
    }

    public async Task<Reserva> CriarReservaAsync(
        ReservaCreateDto dto,
        int? idFuncionario,
        string? perfilUtilizador,
        int? idUtilizador,
        string? idempotencyKey = null,
        string? ip = null,
        string idioma = "pt",
        CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existente = await _db.Reservas
                .Include(r => r.Cliente)
                .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
                .FirstOrDefaultAsync(r => r.IdempotencyKey == idempotencyKey, ct);
            if (existente is not null)
                return existente;
        }

        var nHospedes = dto.n_hospedes ?? (dto.n_adultos + dto.n_criancas);
        var nAdultos = dto.n_hospedes.HasValue && dto.n_adultos == 1 && dto.n_criancas == 0
            ? Math.Max(1, dto.n_hospedes.Value)
            : dto.n_adultos;

        if (dto.data_saida <= dto.data_entrada)
            throw new DomainException(400, "A data de saída deve ser posterior à data de entrada.");

        var noites = dto.data_saida.DayNumber - dto.data_entrada.DayNumber;
        var estMin = await _cfg.GetIntAsync("estadia_minima_noites", ct);
        var estMax = await _cfg.GetIntAsync("estadia_maxima_noites", ct);
        if (noites < estMin || noites > estMax)
            throw new DomainException(400, $"A estadia deve ter entre {estMin} e {estMax} noite(s).");

        var antMax = await _cfg.GetIntAsync("antecedencia_maxima_dias", ct);
        if (dto.data_entrada.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow).DayNumber > antMax)
            throw new DomainException(400, $"A antecedência máxima permitida é de {antMax} dias.");

        var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.IdCliente == dto.id_cliente && c.Activo, ct);
        if (cliente is null)
            throw new DomainException(404, "Cliente não encontrado.");

        int idQuarto;
        if (dto.id_quarto.HasValue)
        {
            idQuarto = dto.id_quarto.Value;
        }
        else if (dto.id_tipo.HasValue)
        {
            var livres = await _disp.ListarQuartosDisponiveisAsync(dto.data_entrada, dto.data_saida, nHospedes, dto.id_tipo, ct);
            if (livres.Count == 0)
                throw new DomainException(409, "Não existem quartos disponíveis desta tipologia para as datas seleccionadas.");
            idQuarto = livres[0].IdQuarto;
        }
        else
        {
            throw new DomainException(400, "Indique o quarto ou a tipologia de suíte.");
        }

        // Transacção SERIALIZABLE via CreateExecutionStrategy() com repetição em caso de deadlock (erro 1205)
        var strategy = _db.Database.CreateExecutionStrategy();
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

                    var quarto = await _db.Quartos
                        .Include(q => q.TipoQuarto)
                        .FirstOrDefaultAsync(q => q.IdQuarto == idQuarto && q.Activo, ct);

                    if (quarto is null || !quarto.TipoQuarto.Activo)
                        throw new DomainException(404, "Quarto não encontrado.");

                    if (nHospedes < 1 || nHospedes > quarto.TipoQuarto.MaxHospedes)
                        throw new DomainException(400, $"O número de hóspedes ({nHospedes}) excede o máximo permitido para a suíte ({quarto.TipoQuarto.MaxHospedes}).");

                    var extrasSofa = Math.Max(0, nHospedes - quarto.TipoQuarto.Capacidade);
                    if (extrasSofa > 0 && quarto.TipoQuarto.CamasSofa <= 0)
                        throw new DomainException(400, $"A suíte {quarto.TipoQuarto.Designacao} não dispõe de sofás-cama para hóspedes extra (capacidade: {quarto.TipoQuarto.Capacidade}).");

                    if (quarto.Estado == "manutencao")
                        throw new DomainException(400, "O quarto seleccionado encontra-se em manutenção.");

                    if (quarto.BloqueadoAte.HasValue && quarto.BloqueadoAte.Value >= dto.data_entrada)
                        throw new DomainException(409, $"Quarto bloqueado até {quarto.BloqueadoAte.Value:yyyy-MM-dd}.");

                    var overbooking = await _cfg.GetBoolAsync("overbooking_permitido", ct);
                    if (!overbooking && await _disp.VerificarSobreposicaoAsync(idQuarto, dto.data_entrada, dto.data_saida, null, ct))
                    {
                        var alts = await _disp.ListarQuartosDisponiveisAsync(dto.data_entrada, dto.data_saida, nHospedes, null, ct);
                        var sug = alts.Count > 0
                            ? $" Quartos alternativos livres: {string.Join(", ", alts.Take(3).Select(a => a.Numero))}."
                            : " Sugestão: consulte outras datas ou tipologias.";
                        throw new DomainException(409, $"O quarto já possui uma reserva ou hospedagem activa para as datas seleccionadas.{sug}");
                    }

                    if (dto.desconto_percentagem > 0 && string.IsNullOrWhiteSpace(dto.desconto_motivo))
                        throw new DomainException(400, "A aplicação de desconto exige um motivo obrigatório.");

                    var limiteRec = await _cfg.GetIntAsync("desconto_maximo_recepcionista", ct);
                    var descontoAprovado = !(dto.desconto_percentagem > limiteRec && perfilUtilizador == "recepcionista");

                    var camaExtra = dto.preferencias?.cama_extra ?? false;
                    var extrasParaTaxa = extrasSofa > 0
                        ? extrasSofa
                        : (camaExtra && quarto.TipoQuarto.CamasSofa > 0 ? 1 : 0);
                    var detalhe = await _preco.CalcularPrecoDetalhadoAsync(
                        quarto.IdTipo,
                        dto.data_entrada,
                        dto.data_saida,
                        descontoAprovado ? dto.desconto_percentagem : 0,
                        extrasParaTaxa,
                        ct);

                    DateTime? expiraEm = null;
                    if (dto.estado == "pendente")
                    {
                        var horasExp = await _cfg.GetIntAsync("pendente_expira_horas", ct);
                        expiraEm = DateTime.UtcNow.AddHours(horasExp > 0 ? horasExp : 24);
                    }

                    TimeOnly? horaChegada = null;
                    if (!string.IsNullOrWhiteSpace(dto.hora_chegada_prevista) && TimeOnly.TryParse(dto.hora_chegada_prevista, out var hc))
                        horaChegada = hc;

                    var codigo = await GerarCodigoReservaAsync(dto.data_entrada.Year, ct);
                    var reserva = new Reserva
                    {
                        Codigo = codigo,
                        IdCliente = dto.id_cliente,
                        IdQuarto = idQuarto,
                        DataEntrada = dto.data_entrada,
                        DataSaida = dto.data_saida,
                        NHospedes = nHospedes,
                        NAdultos = nAdultos,
                        NCriancas = dto.n_criancas,
                        Estado = dto.estado,
                        ValorTotal = detalhe.total,
                        DataCriacao = DateTime.UtcNow,
                        IdFuncionario = idFuncionario,
                        Origem = dto.origem,
                        PedidosEspeciais = dto.pedidos_especiais,
                        DescontoPercentagem = dto.desconto_percentagem,
                        DescontoMotivo = dto.desconto_motivo,
                        MotivoDesconto = dto.desconto_motivo,
                        DescontoAprovado = descontoAprovado,
                        ExpiraEm = expiraEm,
                        DetalheNoitesJson = JsonSerializer.Serialize(detalhe),
                        HoraChegadaPrevista = horaChegada,
                        PreferenciasJson = dto.preferencias is not null ? JsonSerializer.Serialize(dto.preferencias) : null,
                        TransferAeroporto = dto.transfer_aeroporto,
                        VooNumero = dto.voo_numero,
                        VooHoraChegada = dto.voo_hora_chegada,
                        AceitePolitica = dto.aceite_politica,
                        AceiteDados = dto.aceite_dados,
                        MetodoSinal = dto.metodo_sinal,
                        ObservacoesInternas = dto.observacoes_internas,
                        IdempotencyKey = idempotencyKey,
                        Idioma = idioma,
                    };

                    _db.Reservas.Add(reserva);
                    await _db.SaveChangesAsync(ct);

                    if (dto.criancas_idades is { Count: > 0 })
                    {
                        foreach (var idade in dto.criancas_idades)
                            _db.ReservaCriancas.Add(new ReservaCrianca { IdReserva = reserva.IdReserva, Idade = idade });
                    }

                    if (dto.sinal_imediato > 0 && !string.IsNullOrWhiteSpace(dto.metodo_sinal) && idFuncionario.HasValue)
                    {
                        _db.Pagamentos.Add(new Pagamento
                        {
                            IdReserva = reserva.IdReserva,
                            Valor = dto.sinal_imediato,
                            Metodo = dto.metodo_sinal,
                            Tipo = "sinal",
                            Estado = dto.metodo_sinal == "transferencia" ? "por_validar" : "confirmado",
                            NumeroComprovativo = await GerarNumeroComprovativoAsync(DateTime.UtcNow.Year, ct),
                            IdFuncionario = idFuncionario.Value,
                        });
                    }

                    _audit.Registar(idUtilizador, "reserva.criada", "reserva", reserva.IdReserva,
                        depois: new { codigo = reserva.Codigo, estado = reserva.Estado, valor_total = reserva.ValorTotal }, ip: ip);

                    if (reserva.Estado == "confirmada")
                    {
                        await EmitirEventoAsync("reserva.confirmada", new ReservaConfirmadaEvent(reserva.IdReserva, reserva.Codigo, reserva.IdQuarto, reserva.IdCliente), ct);
                        await _notif.EnviarAsync("confirmacao_reserva", cliente.Email, idioma, new()
                        {
                            ["codigo"] = reserva.Codigo,
                            ["entrada"] = dto.data_entrada.ToString("yyyy-MM-dd"),
                            ["saida"] = dto.data_saida.ToString("yyyy-MM-dd"),
                        }, ct);
                    }

                    await _db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);

                    reserva.Cliente = cliente;
                    reserva.Quarto = quarto;
                    return reserva;
                });
            }
            catch (SqlException ex) when (ex.Number == 1205 && tentativa < 3)
            {
                _db.ChangeTracker.Clear();
                await Task.Delay(50 * tentativa, ct);
            }
        }
    }

    public async Task<Reserva> ConfirmarReservaAsync(int idReserva, int? idFuncionario, int? idUtilizador, string? ip = null, CancellationToken ct = default)
    {
        var reserva = await _db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(r => r.IdReserva == idReserva, ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        ValidarTransicao(reserva.Estado, "confirmada");
        var antes = new { estado = reserva.Estado };
        reserva.Estado = "confirmada";
        reserva.RotuloVersao++;
        reserva.ExpiraEm = null;
        if (idFuncionario.HasValue) reserva.IdFuncionario = idFuncionario;

        _audit.Registar(idUtilizador, "reserva.confirmada", "reserva", idReserva, antes, new { estado = "confirmada" }, ip);
        await EmitirEventoAsync("reserva.confirmada", new ReservaConfirmadaEvent(reserva.IdReserva, reserva.Codigo, reserva.IdQuarto, reserva.IdCliente), ct);
        await _db.SaveChangesAsync(ct);

        await _notif.EnviarAsync("confirmacao_reserva", reserva.Cliente.Email, reserva.Idioma, new()
        {
            ["codigo"] = reserva.Codigo,
            ["entrada"] = reserva.DataEntrada.ToString("yyyy-MM-dd"),
            ["saida"] = reserva.DataSaida.ToString("yyyy-MM-dd"),
        }, ct);

        return reserva;
    }

    public async Task<(Reserva Reserva, decimal SinalRetido, bool Tardio, string Mensagem)> CancelarReservaAsync(
        int idReserva,
        int? idFuncionario,
        DateTime? agora = null,
        string? motivo = null,
        int? idUtilizador = null,
        string? ip = null,
        CancellationToken ct = default)
    {
        var reserva = await _db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(r => r.IdReserva == idReserva, ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        ValidarTransicao(reserva.Estado, "cancelada");

        var refAgora = agora ?? DateTime.UtcNow;
        var horaCi = ParseHora(await _cfg.GetStringAsync("hora_checkin", ct));
        var checkinPrevisto = reserva.DataEntrada.ToDateTime(horaCi, DateTimeKind.Utc);
        var horasRestantes = (checkinPrevisto - refAgora).TotalHours;
        var horasGratuito = await _cfg.GetIntAsync("cancelamento_gratuito_horas", ct);
        var tardio = horasRestantes < horasGratuito;

        var totalSinal = await _db.Pagamentos
            .Where(p => p.IdReserva == idReserva && p.Tipo == "sinal" && p.Estado == "confirmado")
            .SumAsync(p => (decimal?)p.Valor, ct) ?? 0m;

        var (primeiraNoite, _) = await _preco.ObterPrecoNoiteAsync(reserva.Quarto.IdTipo, reserva.DataEntrada, ct);
        var penNoites = await _cfg.GetIntAsync("cancelamento_tardio_penalizacao", ct);
        var sinalRetido = tardio && totalSinal > 0 ? Math.Min(totalSinal, primeiraNoite * penNoites) : 0m;

        var antes = new { estado = reserva.Estado };
        reserva.Estado = "cancelada";
        reserva.RotuloVersao++;
        reserva.MotivoCancelamento = motivo;
        reserva.DataCancelamento = refAgora;
        if (idFuncionario.HasValue) reserva.IdFuncionario = idFuncionario;

        _audit.Registar(idUtilizador, "reserva.cancelada", "reserva", idReserva, antes,
            new { estado = "cancelada", motivo, sinal_retido = sinalRetido }, ip);
        await EmitirEventoAsync("reserva.cancelada", new ReservaCanceladaEvent(reserva.IdReserva, reserva.Codigo, reserva.IdQuarto, reserva.IdCliente, sinalRetido), ct);
        await _db.SaveChangesAsync(ct);

        var msg = tardio && sinalRetido > 0
            ? $"Reserva cancelada dentro das {horasGratuito}h prévias: retenção aplicada de {sinalRetido:N0} Kz."
            : "Reserva cancelada sem encargos.";

        return (reserva, sinalRetido, tardio, msg);
    }

    public async Task<Reserva> ReabrirReservaAsync(int idReserva, string motivo, int idFuncionario, int idUtilizador, string? ip = null, CancellationToken ct = default)
    {
        var reserva = await _db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(r => r.IdReserva == idReserva, ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        if (reserva.Estado != "cancelada")
            throw new DomainException(400, "Apenas reservas canceladas podem ser reabertas.");

        if (string.IsNullOrWhiteSpace(motivo))
            throw new DomainException(400, "O motivo é obrigatório para reabrir uma reserva.");

        if (await _disp.VerificarSobreposicaoAsync(reserva.IdQuarto, reserva.DataEntrada, reserva.DataSaida, idReserva, ct))
            throw new DomainException(409, "O quarto já se encontra ocupado ou reservado para estas datas.");

        reserva.Estado = "confirmada";
        reserva.RotuloVersao++;
        reserva.MotivoCancelamento = null;
        reserva.DataCancelamento = null;
        reserva.IdFuncionario = idFuncionario;

        _audit.Registar(idUtilizador, "reserva.reaberta", "reserva", idReserva,
            new { estado = "cancelada" }, new { estado = "confirmada", motivo }, ip);
        await _db.SaveChangesAsync(ct);
        return reserva;
    }

    public async Task<Reserva> MarcarNoShowAsync(int idReserva, int? idFuncionario, int? idUtilizador, DateTime? agora = null, string? ip = null, CancellationToken ct = default)
    {
        var reserva = await _db.Reservas
            .Include(r => r.Cliente)
            .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
            .FirstOrDefaultAsync(r => r.IdReserva == idReserva, ct)
            ?? throw new DomainException(404, "Reserva não encontrada.");

        ValidarTransicao(reserva.Estado, "no_show");

        var refAgora = agora ?? DateTime.UtcNow;
        var horaLim = ParseHora(await _cfg.GetStringAsync("no_show_hora_limite", ct));
        var limiteDt = reserva.DataEntrada.ToDateTime(horaLim, DateTimeKind.Utc);
        if (refAgora < limiteDt)
            throw new DomainException(400, $"Só é possível marcar no-show após as {horaLim:HH:mm} do dia de entrada.");

        reserva.Estado = "no_show";
        reserva.RotuloVersao++;

        var (primeiraNoite, _) = await _preco.ObterPrecoNoiteAsync(reserva.Quarto.IdTipo, reserva.DataEntrada, ct);
        var pctPen = await _cfg.GetIntAsync("no_show_penalizacao", ct);
        var valorPen = Math.Round(primeiraNoite * pctPen / 100m, 0, MidpointRounding.AwayFromZero);

        if (valorPen > 0 && idFuncionario.HasValue)
        {
            _db.Pagamentos.Add(new Pagamento
            {
                IdReserva = reserva.IdReserva,
                Valor = valorPen,
                Metodo = "tpa",
                Tipo = "penalizacao",
                Estado = "confirmado",
                NumeroComprovativo = await GerarNumeroComprovativoAsync(refAgora.Year, ct),
                IdFuncionario = idFuncionario.Value,
            });
        }

        _audit.Registar(idUtilizador, "reserva.no_show", "reserva", idReserva,
            new { estado = "confirmada" }, new { estado = "no_show", penalizacao = valorPen }, ip);
        await _db.SaveChangesAsync(ct);
        return reserva;
    }

    public async Task<Hospedagem> RealizarCheckinAsync(
        CheckinRequestDto req,
        int idFuncionario,
        int? idUtilizador,
        DateOnly? hojeOverride = null,
        DateTime? agoraOverride = null,
        string? ip = null,
        CancellationToken ct = default)
    {
        var dataRef = hojeOverride ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var refAgora = agoraOverride ?? DateTime.UtcNow;

        Reserva? reserva = null;
        Cliente? cliente;
        Quarto? quarto;

        if (req.id_reserva.HasValue)
        {
            reserva = await _db.Reservas
                .Include(r => r.Cliente)
                .Include(r => r.Quarto).ThenInclude(q => q.TipoQuarto)
                .FirstOrDefaultAsync(r => r.IdReserva == req.id_reserva.Value, ct)
                ?? throw new DomainException(404, "Reserva não encontrada.");

            if (reserva.Estado is not ("pendente" or "confirmada"))
                throw new DomainException(400, $"Reserva no estado '{reserva.Estado}' não permite check-in.");

            if (reserva.DataEntrada > dataRef)
                throw new DomainException(400, "Não é possível realizar check-in antes da data de entrada prevista.");

            cliente = reserva.Cliente;
            quarto = reserva.Quarto;
        }
        else
        {
            if (!req.id_cliente.HasValue || !req.id_quarto.HasValue || !req.data_saida_prevista.HasValue)
                throw new DomainException(400, "Para walk-in indique cliente, quarto e data de saída prevista.");

            if (req.data_saida_prevista.Value <= dataRef)
                throw new DomainException(400, "A data de saída deve ser posterior à data de entrada.");

            cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.IdCliente == req.id_cliente.Value && c.Activo, ct);
            quarto = await _db.Quartos.Include(q => q.TipoQuarto).FirstOrDefaultAsync(q => q.IdQuarto == req.id_quarto.Value && q.Activo, ct);
            if (quarto is not null && await _disp.VerificarSobreposicaoAsync(quarto.IdQuarto, dataRef, req.data_saida_prevista.Value, null, ct))
                throw new DomainException(409, "O quarto tem uma reserva sobreposta para este período.");
        }

        if (cliente is null || !cliente.Activo)
            throw new DomainException(404, "Cliente não encontrado.");

        if (string.IsNullOrWhiteSpace(cliente.BiPassaporte) || cliente.BiPassaporte.Trim().Length < 4)
            throw new DomainException(400, "Documento de identificação (BI/Passaporte) obrigatório para efectuar check-in.");

        var restricao = await _db.Restricoes.AsNoTracking()
            .FirstOrDefaultAsync(r => r.IdCliente == cliente.IdCliente && r.Activo, ct);
        if (restricao is not null && !req.aprovacao_gestor_restricao)
            throw new DomainException(403, $"Cliente com restrição activa ({restricao.Motivo}). Exige aprovação do gestor.");

        if (quarto is null || quarto.Estado != "livre")
            throw new DomainException(409, $"O quarto não está livre para check-in (estado actual: {quarto?.Estado ?? "desconhecido"}).");

        decimal taxaAntecipada = 0;
        if (req.aplicar_taxa_antecipada)
        {
            var (diaria, _) = await _preco.ObterPrecoNoiteAsync(quarto.IdTipo, dataRef, ct);
            var pct = refAgora.Hour < 10
                ? await _cfg.GetIntAsync("checkin_antecipado_antes_10_taxa", ct)
                : await _cfg.GetIntAsync("checkin_antecipado_taxa", ct);
            taxaAntecipada = Math.Round(diaria * pct / 100m, 0, MidpointRounding.AwayFromZero);
        }

        if (reserva is null)
        {
            var det = await _preco.CalcularPrecoDetalhadoAsync(quarto.IdTipo, dataRef, req.data_saida_prevista!.Value, ct: ct);
            reserva = new Reserva
            {
                Codigo = await GerarCodigoReservaAsync(dataRef.Year, ct),
                IdCliente = cliente.IdCliente,
                IdQuarto = quarto.IdQuarto,
                DataEntrada = dataRef,
                DataSaida = req.data_saida_prevista!.Value,
                NHospedes = req.n_hospedes ?? 1,
                NAdultos = req.n_hospedes ?? 1,
                Estado = "em_curso",
                ValorTotal = det.total,
                IdFuncionario = idFuncionario,
                Origem = "recepcao",
            };
            _db.Reservas.Add(reserva);
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            reserva.Estado = "em_curso";
            reserva.RotuloVersao++;
        }

        quarto.Estado = "ocupado";
        var horaCo = await _cfg.GetStringAsync("hora_checkout", ct);
        var hospedagem = new Hospedagem
        {
            IdReserva = reserva.IdReserva,
            IdCliente = cliente.IdCliente,
            IdQuarto = quarto.IdQuarto,
            DataCheckin = refAgora,
            Estado = "activa",
            IdFuncionario = idFuncionario,
            HoraPrevistaSaida = horaCo,
            Observacoes = req.observacoes,
            CaucaoValor = Math.Max(0, req.caucao_valor),
            CaucaoMetodo = req.caucao_metodo,
            TaxaCheckinAntecipado = taxaAntecipada,
        };
        _db.Hospedagens.Add(hospedagem);
        await _db.SaveChangesAsync(ct);

        if (req.acompanhantes is { Count: > 0 })
        {
            foreach (var a in req.acompanhantes.Where(x => !string.IsNullOrWhiteSpace(x.nome)))
            {
                _db.Acompanhantes.Add(new HospedeAcompanhante
                {
                    IdHospedagem = hospedagem.IdHospedagem,
                    Nome = a.nome.Trim(),
                    BiPassaporte = a.bi_passaporte,
                    DataNascimento = a.data_nascimento,
                    Parentesco = a.parentesco,
                });
            }
        }

        _audit.Registar(idUtilizador, "hospedagem.checkin", "hospedagem", hospedagem.IdHospedagem,
            depois: new { quarto = quarto.Numero, reserva = reserva.Codigo, caucao = req.caucao_valor }, ip: ip);
        await EmitirEventoAsync("hospedagem.checkin", new HospedagemCheckinEvent(hospedagem.IdHospedagem, hospedagem.IdQuarto, hospedagem.IdCliente, hospedagem.IdReserva), ct);
        await _db.SaveChangesAsync(ct);

        hospedagem.Cliente = cliente;
        hospedagem.Quarto = quarto;
        hospedagem.Reserva = reserva;
        return hospedagem;
    }

    public async Task<Hospedagem> MudarQuartoEstadiaAsync(int idHospedagem, MudancaQuartoDto req, int idFuncionario, int idUtilizador, string? ip = null, CancellationToken ct = default)
    {
        var hosp = await _db.Hospedagens
            .Include(h => h.Reserva)
            .Include(h => h.Quarto).ThenInclude(q => q.TipoQuarto)
            .Include(h => h.Cliente)
            .FirstOrDefaultAsync(h => h.IdHospedagem == idHospedagem && h.Estado == "activa", ct)
            ?? throw new DomainException(404, "Hospedagem activa não encontrada.");

        var novoQuarto = await _db.Quartos.Include(q => q.TipoQuarto)
            .FirstOrDefaultAsync(q => q.IdQuarto == req.novo_id_quarto && q.Activo, ct);
        if (novoQuarto is null || novoQuarto.Estado != "livre")
            throw new DomainException(409, "O novo quarto seleccionado não está livre.");

        if (novoQuarto.IdTipo < hosp.Quarto.IdTipo && novoQuarto.TipoQuarto.AreaM2 < hosp.Quarto.TipoQuarto.AreaM2)
            throw new DomainException(400, "A mudança de quarto só é permitida para tipologia igual ou superior (upgrade).");

        if (hosp.Reserva is not null)
        {
            var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
            if (await _disp.VerificarSobreposicaoAsync(req.novo_id_quarto, hoje, hosp.Reserva.DataSaida, hosp.IdReserva, ct))
                throw new DomainException(409, "O novo quarto já tem reserva para o restante período.");
        }

        var agora = DateTime.UtcNow;
        hosp.Quarto.Estado = "por_limpar";
        hosp.Estado = "encerrada";
        hosp.DataCheckout = agora;

        novoQuarto.Estado = "ocupado";
        if (hosp.Reserva is not null)
        {
            hosp.Reserva.IdQuarto = novoQuarto.IdQuarto;
            hosp.Reserva.RotuloVersao++;
            if (req.ajustar_preco_upgrade)
            {
                var det = await _preco.CalcularPrecoDetalhadoAsync(novoQuarto.IdTipo, hosp.Reserva.DataEntrada, hosp.Reserva.DataSaida, ct: ct);
                hosp.Reserva.ValorTotal = det.total;
            }
        }

        var novaHosp = new Hospedagem
        {
            IdReserva = hosp.IdReserva,
            IdCliente = hosp.IdCliente,
            IdQuarto = novoQuarto.IdQuarto,
            DataCheckin = agora,
            Estado = "activa",
            IdFuncionario = idFuncionario,
            HoraPrevistaSaida = hosp.HoraPrevistaSaida,
            CaucaoValor = hosp.CaucaoValor,
            CaucaoMetodo = hosp.CaucaoMetodo,
            TaxaCheckinAntecipado = hosp.TaxaCheckinAntecipado,
            Observacoes = $"Transferido do quarto {hosp.Quarto.Numero}: {req.motivo}",
        };
        _db.Hospedagens.Add(novaHosp);
        await _db.SaveChangesAsync(ct);

        _audit.Registar(idUtilizador, "hospedagem.mudanca_quarto", "hospedagem", novaHosp.IdHospedagem,
            new { id_quarto = hosp.IdQuarto }, new { id_quarto = novoQuarto.IdQuarto, req.motivo }, ip);
        await _db.SaveChangesAsync(ct);

        novaHosp.Cliente = hosp.Cliente;
        novaHosp.Quarto = novoQuarto;
        novaHosp.Reserva = hosp.Reserva;
        return novaHosp;
    }

    public async Task<Reserva> EstenderEstadiaAsync(int idHospedagem, DateOnly novaDataSaida, int idUtilizador, string? ip = null, CancellationToken ct = default)
    {
        var hosp = await _db.Hospedagens
            .Include(h => h.Reserva).ThenInclude(r => r!.Quarto).ThenInclude(q => q.TipoQuarto)
            .Include(h => h.Cliente)
            .FirstOrDefaultAsync(h => h.IdHospedagem == idHospedagem && h.Estado == "activa", ct);

        if (hosp?.Reserva is null)
            throw new DomainException(404, "Hospedagem activa com reserva não encontrada.");

        var reserva = hosp.Reserva;
        if (novaDataSaida <= reserva.DataSaida)
            throw new DomainException(400, "A nova data de saída deve ser posterior à data de saída actual.");

        if (await _disp.VerificarSobreposicaoAsync(reserva.IdQuarto, reserva.DataSaida, novaDataSaida, reserva.IdReserva, ct))
        {
            var alts = await _disp.ListarQuartosDisponiveisAsync(reserva.DataSaida, novaDataSaida, reserva.NHospedes, null, ct);
            var sug = alts.Count > 0 ? $" Quartos livres: {string.Join(", ", alts.Take(3).Select(a => a.Numero))}." : "";
            throw new DomainException(409, $"O quarto actual não está disponível para a extensão.{sug}");
        }

        var antes = new { data_saida = reserva.DataSaida, valor_total = reserva.ValorTotal };
        reserva.DataSaida = novaDataSaida;
        reserva.RotuloVersao++;
        var det = await _preco.CalcularPrecoDetalhadoAsync(reserva.Quarto.IdTipo, reserva.DataEntrada, novaDataSaida, ct: ct);
        reserva.ValorTotal = det.total;

        _audit.Registar(idUtilizador, "hospedagem.extensao", "reserva", reserva.IdReserva, antes,
            new { data_saida = novaDataSaida, valor_total = reserva.ValorTotal }, ip);
        await _db.SaveChangesAsync(ct);
        return reserva;
    }

    public async Task<ContaHospedagemDto> CalcularContaAlojamentoAsync(int idHospedagem, CancellationToken ct = default)
    {
        var hosp = await _db.Hospedagens
            .Include(h => h.Quarto)
            .Include(h => h.Cliente)
            .Include(h => h.Reserva)
            .FirstOrDefaultAsync(h => h.IdHospedagem == idHospedagem, ct)
            ?? throw new DomainException(404, "Hospedagem não encontrada.");

        int noites;
        decimal valorAlojamento;
        if (hosp.Reserva is not null)
        {
            noites = Math.Max(1, hosp.Reserva.DataSaida.DayNumber - hosp.Reserva.DataEntrada.DayNumber);
            valorAlojamento = hosp.Reserva.ValorTotal;
        }
        else
        {
            var dIn = DateOnly.FromDateTime(hosp.DataCheckin);
            var dOut = DateOnly.FromDateTime(hosp.DataCheckout ?? DateTime.UtcNow);
            noites = Math.Max(1, dOut.DayNumber - dIn.DayNumber);
            var det = await _preco.CalcularPrecoDetalhadoAsync(hosp.Quarto.IdTipo, dIn, dIn.AddDays(noites), ct: ct);
            valorAlojamento = det.subtotal_alojamento;
        }

        var suplementos = hosp.TaxaCheckinAntecipado + hosp.TaxaCheckoutTardio;
        var consumos = await _consumos.ObterConsumosAsync(idHospedagem, ct);
        var totalConsumos = consumos.Sum(c => c.subtotal);

        var totalPago = await _db.Pagamentos
            .Where(p => p.Estado == "confirmado" &&
                        (p.Tipo == "sinal" || p.Tipo == "final" || p.Tipo == "penalizacao") &&
                        (p.IdHospedagem == idHospedagem || (hosp.IdReserva != null && p.IdReserva == hosp.IdReserva)))
            .SumAsync(p => (decimal?)p.Valor, ct) ?? 0m;

        var totalGeral = valorAlojamento + suplementos + totalConsumos;
        var saldo = Math.Max(0, totalGeral - totalPago);

        return new ContaHospedagemDto(
            hosp.IdHospedagem,
            hosp.Quarto.Numero,
            hosp.Cliente.Nome,
            noites,
            valorAlojamento,
            suplementos,
            hosp.CaucaoValor,
            consumos,
            totalConsumos,
            totalPago,
            totalGeral,
            saldo);
    }

    public async Task<Hospedagem> RealizarCheckoutAsync(
        int idHospedagem,
        CheckoutRequestDto req,
        int idFuncionario,
        int? idUtilizador,
        DateTime? agoraOverride = null,
        string? ip = null,
        CancellationToken ct = default)
    {
        var hosp = await _db.Hospedagens
            .Include(h => h.Quarto)
            .Include(h => h.Cliente)
            .Include(h => h.Reserva)
            .FirstOrDefaultAsync(h => h.IdHospedagem == idHospedagem, ct)
            ?? throw new DomainException(404, "Hospedagem não encontrada.");

        if (hosp.Estado != "activa")
            throw new DomainException(400, "Esta hospedagem já foi encerrada.");

        var refAgora = agoraOverride ?? DateTime.UtcNow;
        if (req.aplicar_taxa_tardia)
        {
            var (diaria, _) = await _preco.ObterPrecoNoiteAsync(hosp.Quarto.IdTipo, DateOnly.FromDateTime(refAgora), ct);
            var pct = refAgora.Hour >= 18
                ? await _cfg.GetIntAsync("checkout_tardio_apos_18_taxa", ct)
                : await _cfg.GetIntAsync("checkout_tardio_taxa", ct);
            hosp.TaxaCheckoutTardio = Math.Round(diaria * pct / 100m, 0, MidpointRounding.AwayFromZero);
        }

        var conta = await CalcularContaAlojamentoAsync(idHospedagem, ct);
        var montante = req.valor_pago ?? conta.saldo_a_pagar;

        if (montante < conta.saldo_a_pagar && !req.autorizar_conta_aberta)
            throw new DomainException(400, $"Saldo em aberto de {conta.saldo_a_pagar - montante:N0} Kz. Registe o pagamento integral ou solicite autorização do gestor.");

        if (montante < conta.saldo_a_pagar && req.autorizar_conta_aberta)
        {
            if (string.IsNullOrWhiteSpace(req.motivo_conta_aberta))
                throw new DomainException(400, "Indique o motivo para encerrar com conta em aberto.");
            hosp.ContaEmAberto = true;
            hosp.MotivoContaAberta = req.motivo_conta_aberta.Trim();
        }

        if (montante > 0)
        {
            _db.Pagamentos.Add(new Pagamento
            {
                IdReserva = hosp.IdReserva,
                IdHospedagem = hosp.IdHospedagem,
                Valor = montante,
                Metodo = req.metodo_pagamento,
                Tipo = "final",
                Estado = req.metodo_pagamento == "transferencia" ? "por_validar" : "confirmado",
                NumeroComprovativo = await GerarNumeroComprovativoAsync(refAgora.Year, ct),
                IdFuncionario = idFuncionario,
            });
        }

        hosp.DataCheckout = refAgora;
        hosp.Estado = "encerrada";
        hosp.Quarto.Estado = "por_limpar";

        if (hosp.Reserva is not null)
        {
            ValidarTransicao(hosp.Reserva.Estado, "concluida");
            hosp.Reserva.Estado = "concluida";
            hosp.Reserva.RotuloVersao++;
        }

        _audit.Registar(idUtilizador, "hospedagem.checkout", "hospedagem", idHospedagem,
            depois: new { total_geral = conta.total_geral, valor_pago = montante, conta_em_aberto = hosp.ContaEmAberto }, ip: ip);
        await EmitirEventoAsync("hospedagem.checkout",
            new HospedagemCheckoutEvent(hosp.IdHospedagem, hosp.IdQuarto, hosp.IdCliente, conta.valor_alojamento, conta.total_consumos), ct);

        await _db.SaveChangesAsync(ct);

        if (hosp.Reserva is not null)
            await _notif.EnviarAsync("agradecimento_checkout", hosp.Cliente.Email, hosp.Reserva.Idioma, new() { ["codigo"] = hosp.Reserva.Codigo }, ct);

        return hosp;
    }

    public async Task<Pagamento> EstornarPagamentoAsync(int idPagamento, string motivo, int idFuncionario, int idUtilizador, string? ip = null, CancellationToken ct = default)
    {
        var pag = await _db.Pagamentos.FirstOrDefaultAsync(p => p.IdPagamento == idPagamento, ct)
            ?? throw new DomainException(404, "Pagamento não encontrado.");

        if (pag.Estado == "estornado")
            throw new DomainException(400, "Este pagamento já foi estornado.");

        if (string.IsNullOrWhiteSpace(motivo))
            throw new DomainException(400, "O motivo do estorno é obrigatório.");

        pag.Estado = "estornado";
        pag.MotivoEstorno = motivo.Trim();

        _db.Pagamentos.Add(new Pagamento
        {
            IdReserva = pag.IdReserva,
            IdHospedagem = pag.IdHospedagem,
            Valor = pag.Valor,
            Metodo = pag.Metodo,
            Tipo = "reembolso",
            Estado = "confirmado",
            NumeroComprovativo = await GerarNumeroComprovativoAsync(DateTime.UtcNow.Year, ct),
            MotivoEstorno = $"Estorno de #{pag.IdPagamento}: {motivo.Trim()}",
            IdFuncionario = idFuncionario,
        });

        _audit.Registar(idUtilizador, "pagamento.estornado", "pagamento", idPagamento,
            new { estado = "confirmado", valor = pag.Valor }, new { estado = "estornado", motivo }, ip);
        await _db.SaveChangesAsync(ct);
        return pag;
    }

    public async Task<FechoCaixa> FecharTurnoCaixaAsync(int idFuncionario, string turno, decimal totalDeclarado, int idUtilizador, DateOnly? dataRef = null, string? ip = null, CancellationToken ct = default)
    {
        var dia = dataRef ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var inicio = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var fim = dia.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var pags = await _db.Pagamentos.AsNoTracking()
            .Where(p => p.IdFuncionario == idFuncionario &&
                        p.DataPagamento >= inicio && p.DataPagamento <= fim &&
                        p.Estado == "confirmado" &&
                        (p.Tipo == "sinal" || p.Tipo == "final" || p.Tipo == "penalizacao"))
            .ToListAsync(ct);

        var num = pags.Where(p => p.Metodo == "numerario").Sum(p => p.Valor);
        var tpa = pags.Where(p => p.Metodo == "tpa").Sum(p => p.Valor);
        var trf = pags.Where(p => p.Metodo == "transferencia").Sum(p => p.Valor);
        var diferenca = totalDeclarado - (num + tpa + trf);

        var fecho = new FechoCaixa
        {
            IdFuncionario = idFuncionario,
            Data = dia,
            Turno = turno,
            TotalNumerario = num,
            TotalTpa = tpa,
            TotalTransferencia = trf,
            TotalDeclarado = totalDeclarado,
            Diferenca = diferenca,
            Estado = "fechado",
        };
        _db.FechosCaixa.Add(fecho);
        await _db.SaveChangesAsync(ct);

        _audit.Registar(idUtilizador, "caixa.fecho_turno", "fecho_caixa", fecho.Id,
            depois: new { turno, registado = num + tpa + trf, declarado = totalDeclarado, diferenca }, ip: ip);
        await _db.SaveChangesAsync(ct);
        return fecho;
    }

    // =========================================================================
    // IReservasIntegracao (Secção 0.6 e 9)
    // =========================================================================
    public async Task<QuartoIntegracaoDto?> ObterQuartoAsync(int idQuarto, CancellationToken ct = default)
    {
        var q = await _db.Quartos.Include(x => x.TipoQuarto).AsNoTracking()
            .FirstOrDefaultAsync(x => x.IdQuarto == idQuarto, ct);
        return q is null ? null : new QuartoIntegracaoDto(q.IdQuarto, q.Numero, q.Andar, q.IdTipo, q.Estado, q.TipoQuarto.Designacao, q.TipoQuarto.Capacidade);
    }

    public async Task<QuartoIntegracaoDto> AlterarEstadoQuartoAsync(int idQuarto, string novoEstado, bool origemM3, int? idUtilizador, CancellationToken ct = default)
    {
        var validos = new HashSet<string> { "livre", "ocupado", "por_limpar", "manutencao" };
        if (!validos.Contains(novoEstado))
            throw new DomainException(400, $"Estado de quarto inválido: {novoEstado}.");

        var quarto = await _db.Quartos.Include(x => x.TipoQuarto)
            .FirstOrDefaultAsync(x => x.IdQuarto == idQuarto && x.Activo, ct)
            ?? throw new DomainException(404, "Quarto não encontrado.");

        if (quarto.Estado == "por_limpar" && novoEstado == "livre" && !origemM3)
            throw new DomainException(403, "Um quarto 'por limpar' só pode voltar a 'livre' após validação da limpeza pelo M3 (Housekeeping).");

        var antes = new { estado = quarto.Estado };
        quarto.Estado = novoEstado;
        _audit.Registar(idUtilizador, "quarto.estado_alterado", "quarto", idQuarto, antes, new { estado = novoEstado, origemM3 });
        await _db.SaveChangesAsync(ct);

        return new QuartoIntegracaoDto(quarto.IdQuarto, quarto.Numero, quarto.Andar, quarto.IdTipo, quarto.Estado, quarto.TipoQuarto.Designacao, quarto.TipoQuarto.Capacidade);
    }

    public async Task<HospedagemIntegracaoDto?> ObterHospedagemActivaAsync(int idQuarto, CancellationToken ct = default)
    {
        var h = await _db.Hospedagens
            .Include(x => x.Cliente)
            .Include(x => x.Quarto).ThenInclude(q => q.TipoQuarto)
            .Include(x => x.Reserva)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.IdQuarto == idQuarto && x.Estado == "activa", ct);

        return h is null
            ? null
            : new HospedagemIntegracaoDto(h.IdHospedagem, h.IdReserva, h.Reserva?.Codigo, h.IdCliente, h.Cliente.Nome,
                h.IdQuarto, h.Quarto.Numero, h.Quarto.TipoQuarto.Designacao, h.DataCheckin, h.DataCheckout, h.Estado, h.IdFuncionario);
    }

    private async Task EmitirEventoAsync(string tipo, object payload, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        _db.EventosIntegracao.Add(new EventoIntegracao
        {
            Tipo = tipo,
            PayloadJson = json,
            CriadoEm = DateTime.UtcNow,
            Processado = false,
        });
        await _eventBus.PublishLocalAsync(tipo, json, ct);
    }
}
