using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using HotelGest.Core.Contracts;
using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Dtos;
using HotelGest.Reservas.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HotelGest.Reservas.Tests;

[Collection("MsSql")]
public sealed class ReservasDomainTests
{
    private readonly TestWebApplicationFactory _factory;

    public ReservasDomainTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task RN1_01_ReservaSobreposta_DeveSerRejeitada_ESaidaIgualEntradaPermitida()
    {
        using var scope = _factory.Services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<ReservasService>();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var quarto = await db.Quartos.FirstAsync(q => q.Estado == "livre");
        var cliente = await db.Clientes.FirstAsync();
        var baseDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(40);

        var r1 = await svc.CriarReservaAsync(new ReservaCreateDto(
            id_cliente: cliente.IdCliente,
            id_quarto: quarto.IdQuarto,
            id_tipo: null,
            data_entrada: baseDate,
            data_saida: baseDate.AddDays(3),
            n_hospedes: 2,
            n_adultos: 2), idFuncionario: 2, perfilUtilizador: "recepcionista", idUtilizador: 2);

        r1.Codigo.Should().StartWith("PSH-");

        // Sobreposição no mesmo quarto -> erro 409
        var actOverlap = () => svc.CriarReservaAsync(new ReservaCreateDto(
            id_cliente: cliente.IdCliente,
            id_quarto: quarto.IdQuarto,
            id_tipo: null,
            data_entrada: baseDate.AddDays(1),
            data_saida: baseDate.AddDays(4),
            n_hospedes: 2,
            n_adultos: 2), idFuncionario: 2, perfilUtilizador: "recepcionista", idUtilizador: 2);

        await actOverlap.Should().ThrowAsync<DomainException>();

        // Saída == Entrada de outra reserva -> permitido (RN1.01)
        var r2 = await svc.CriarReservaAsync(new ReservaCreateDto(
            id_cliente: cliente.IdCliente,
            id_quarto: quarto.IdQuarto,
            id_tipo: null,
            data_entrada: baseDate.AddDays(3),
            data_saida: baseDate.AddDays(5),
            n_hospedes: 2,
            n_adultos: 2), idFuncionario: 2, perfilUtilizador: "recepcionista", idUtilizador: 2);

        r2.IdReserva.Should().BeGreaterThan(r1.IdReserva);
    }

    [Fact]
    public async Task RN1_02_HospedesAcimaDaCapacidade_DeveSerRejeitado()
    {
        using var scope = _factory.Services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<ReservasService>();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var tipo = await db.TiposQuarto.FirstAsync(t => t.Capacidade == 2);
        var quarto = await db.Quartos.FirstAsync(q => q.IdTipo == tipo.IdTipo);
        var cliente = await db.Clientes.FirstAsync();
        var d = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(60);

        var act = () => svc.CriarReservaAsync(new ReservaCreateDto(
            id_cliente: cliente.IdCliente,
            id_quarto: quarto.IdQuarto,
            id_tipo: null,
            data_entrada: d,
            data_saida: d.AddDays(2),
            n_hospedes: 5,
            n_adultos: 5), idFuncionario: 2, perfilUtilizador: "recepcionista", idUtilizador: 2);

        await act.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task Preco_CalculaMudancaDeEpocaAMeioDaEstadia()
    {
        using var scope = _factory.Services.CreateScope();
        var preco = scope.ServiceProvider.GetRequiredService<PrecoService>();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var tipo = await db.TiposQuarto.Include(t => t.Tarifas).FirstAsync(t => t.Designacao == "Junior Suite");
        var ano = DateTime.UtcNow.Year;
        // 31 de Maio (época baixa = 140 000) + 1 de Junho (época alta = 180 000)
        var entrada = new DateOnly(ano, 5, 31);
        var saida = new DateOnly(ano, 6, 2);

        var calc = await preco.CalcularPrecoDetalhadoAsync(tipo.IdTipo, entrada, saida);
        calc.noites.Should().HaveCount(2);
        calc.subtotal_alojamento.Should().Be(140000m + 180000m);
        calc.total.Should().Be(320000m);
    }

    [Fact]
    public async Task MaquinaEstados_TransicaoInvalida_E_AuditoriaNocturnaIdempotente()
    {
        using var scope = _factory.Services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<ReservasService>();
        var audit = scope.ServiceProvider.GetRequiredService<NightAuditService>();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var rCancelada = await db.Reservas.FirstAsync(r => r.Estado == "cancelada");
        var act = () => svc.ConfirmarReservaAsync(rCancelada.IdReserva, idFuncionario: 2, idUtilizador: 2);
        await act.Should().ThrowAsync<DomainException>();

        var dia = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-10);
        var res1 = await audit.ExecutarFechoDiaAsync(dataRef: dia);
        var res2 = await audit.ExecutarFechoDiaAsync(dataRef: dia);
        res2.taxa_ocupacao_pct.Should().Be(res1.taxa_ocupacao_pct);
        res2.receita_dia.Should().Be(res1.receita_dia);
    }

    [Fact]
    public async Task M3Integracao_QuartoPorLimpar_SoVoltaALivreAposValidacao()
    {
        using var scope = _factory.Services.CreateScope();
        var integracao = scope.ServiceProvider.GetRequiredService<IReservasIntegracao>();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var q = await db.Quartos.FirstAsync(x => x.Estado == "livre");
        q.Estado = "por_limpar";
        await db.SaveChangesAsync();

        var semValidacao = () => integracao.AlterarEstadoQuartoAsync(q.IdQuarto, "livre", false, 1, CancellationToken.None);
        await semValidacao.Should().ThrowAsync<DomainException>();

        var atualizado = await integracao.AlterarEstadoQuartoAsync(q.IdQuarto, "livre", true, 1, CancellationToken.None);
        atualizado.estado.Should().Be("livre");
    }

    [Fact]
    public async Task RBAC_PerfisSemPermissao_Recebem403()
    {
        var client = _factory.CreateClient();

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new { username = "mesa1", password = "mesa123" });
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var json = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
        var token = json.GetProperty("access_token").GetString();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var resResp = await client.GetAsync("/api/reservas/clientes");
        resResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Concorrencia_DoisPedidosSimultaneosMesmoQuarto_ApenasUmTemSucesso()
    {
        using var setupScope = _factory.Services.CreateScope();
        var setupDb = setupScope.ServiceProvider.GetRequiredService<ReservasDbContext>();
        var quarto = await setupDb.Quartos.FirstAsync(q => q.Estado == "livre");
        var cliente = await setupDb.Clientes.FirstAsync();
        var entrada = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(120);
        var saida = entrada.AddDays(2);

        async Task<bool> TentarReservarAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<ReservasService>();
            try
            {
                await svc.CriarReservaAsync(new ReservaCreateDto(
                    id_cliente: cliente.IdCliente,
                    id_quarto: quarto.IdQuarto,
                    id_tipo: null,
                    data_entrada: entrada,
                    data_saida: saida,
                    n_hospedes: 2,
                    n_adultos: 2), idFuncionario: 2, perfilUtilizador: "recepcionista", idUtilizador: 2);
                return true;
            }
            catch (DomainException)
            {
                return false;
            }
        }

        var resultados = await Task.WhenAll(TentarReservarAsync(), TentarReservarAsync());
        resultados.Count(r => r).Should().Be(1);
    }

    [Fact]
    public async Task SqlServerConstraints_CheckUniqueEFk_RejeitamDadosInvalidos()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();
        var quarto = await db.Quartos.FirstAsync();
        var cliente = await db.Clientes.FirstAsync();

        // CHECK data_saida > data_entrada
        var actData = () => db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO [reservas].[reserva]
            ([codigo],[id_cliente],[id_quarto],[data_entrada],[data_saida],[n_hospedes],[n_adultos],[n_criancas],[estado],[valor_total],[origem],[desconto_percentagem],[desconto_aprovado],[rotulo_versao],[idioma],[transfer_aeroporto],[aceite_politica],[aceite_dados])
            VALUES ('PSH-9999-0001',{0},{1},'2027-05-10','2027-05-10',1,1,0,'pendente',1000,'recepcao',0,1,1,'pt',0,1,1)
            """,
            cliente.IdCliente, quarto.IdQuarto);
        await actData.Should().ThrowAsync<Exception>();

        // CHECK estado inválido
        var actEstado = () => db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO [reservas].[reserva]
            ([codigo],[id_cliente],[id_quarto],[data_entrada],[data_saida],[n_hospedes],[n_adultos],[n_criancas],[estado],[valor_total],[origem],[desconto_percentagem],[desconto_aprovado],[rotulo_versao],[idioma],[transfer_aeroporto],[aceite_politica],[aceite_dados])
            VALUES ('PSH-9999-0002',{0},{1},'2027-05-10','2027-05-12',1,1,0,'estado_invalido',1000,'recepcao',0,1,1,'pt',0,1,1)
            """,
            cliente.IdCliente, quarto.IdQuarto);
        await actEstado.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task RowVersion_ConcorrenciaOptimista_LancaDbUpdateConcurrencyException()
    {
        using var s1 = _factory.Services.CreateScope();
        using var s2 = _factory.Services.CreateScope();
        var db1 = s1.ServiceProvider.GetRequiredService<ReservasDbContext>();
        var db2 = s2.ServiceProvider.GetRequiredService<ReservasDbContext>();

        var q1 = await db1.Quartos.FirstAsync(q => q.Estado == "livre");
        var q2 = await db2.Quartos.FirstAsync(q => q.IdQuarto == q1.IdQuarto);

        q1.MotivoBloqueio = "Teste 1";
        await db1.SaveChangesAsync();

        q2.MotivoBloqueio = "Teste 2";
        var act = () => db2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task Secao14_TiposQuarto_ChecksRegrasSeedEFiltros()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();
        var svc = scope.ServiceProvider.GetRequiredService<ReservasService>();
        var voucher = scope.ServiceProvider.GetRequiredService<VoucherService>();

        // 7) Seed cria 36 quartos sem números repetidos e distribuição exacta
        var quartos = await db.Quartos.Include(q => q.TipoQuarto).ToListAsync();
        quartos.Should().HaveCount(36);
        quartos.Select(q => q.Numero).Distinct().Should().HaveCount(36);
        quartos.Count(q => q.TipoQuarto.Designacao == "Standard Twin Suite").Should().Be(8);
        quartos.Count(q => q.TipoQuarto.Designacao == "Standard Suite").Should().Be(10);
        quartos.Count(q => q.TipoQuarto.Designacao == "Junior Suite").Should().Be(6);
        quartos.Count(q => q.TipoQuarto.Designacao == "Executive Suite").Should().Be(5);
        quartos.Count(q => q.TipoQuarto.Designacao == "Premium Suite").Should().Be(4);
        quartos.Count(q => q.TipoQuarto.Designacao == "Deluxe Suite").Should().Be(3);

        // 1) CHECK max_hospedes >= capacidade e camas_json válido no SQL Server
        var actCheckMax = () => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO [reservas].[tipo_quarto] ([designacao],[descricao],[capacidade],[max_hospedes],[area_m2],[n_quartos_dormir],[n_casas_banho],[camas_json],[camas_sofa],[vista],[entrada_privativa],[varanda],[jacuzzi],[acesso_lounge_executivo],[sala_estar],[sala_jantar],[kitchenette],[comodidades],[imagem],[galeria_json],[activo]) VALUES ('Inv1','d',4,2,30,1,1,'[]',0,'piscina',0,0,0,0,1,0,0,'','/img/x.jpg','[]',1)");
        await actCheckMax.Should().ThrowAsync<Exception>();

        var actCheckJson = () => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO [reservas].[tipo_quarto] ([designacao],[descricao],[capacidade],[max_hospedes],[area_m2],[n_quartos_dormir],[n_casas_banho],[camas_json],[camas_sofa],[vista],[entrada_privativa],[varanda],[jacuzzi],[acesso_lounge_executivo],[sala_estar],[sala_jantar],[kitchenette],[comodidades],[imagem],[galeria_json],[activo]) VALUES ('Inv2','d',2,2,30,1,1,'{nao-json',0,'piscina',0,0,0,0,1,0,0,'','/img/x.jpg','[]',1)");
        await actCheckJson.Should().ThrowAsync<Exception>();

        // 2 & 4) 5 hóspedes na Junior Suite (sem sofás-cama) rejeitados
        var junior = await db.TiposQuarto.FirstAsync(t => t.Designacao == "Junior Suite");
        var cliente = await db.Clientes.FirstAsync();
        var d = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(150);

        var actJunior5 = () => svc.CriarReservaAsync(new ReservaCreateDto(
            id_cliente: cliente.IdCliente,
            id_quarto: null,
            id_tipo: junior.IdTipo,
            data_entrada: d,
            data_saida: d.AddDays(2),
            n_hospedes: 5,
            n_adultos: 5), idFuncionario: 2, perfilUtilizador: "recepcionista", idUtilizador: 2);
        await actJunior5.Should().ThrowAsync<DomainException>();

        // 3) 6 hóspedes na Deluxe Suite aceites com taxa de extra (2 x 15 000/noite)
        var deluxe = await db.TiposQuarto.FirstAsync(t => t.Designacao == "Deluxe Suite");
        var rDeluxe = await svc.CriarReservaAsync(new ReservaCreateDto(
            id_cliente: cliente.IdCliente,
            id_quarto: null,
            id_tipo: deluxe.IdTipo,
            data_entrada: d.AddDays(5),
            data_saida: d.AddDays(7),
            n_hospedes: 6,
            n_adultos: 4,
            n_criancas: 2), idFuncionario: 2, perfilUtilizador: "recepcionista", idUtilizador: 2);

        // 2 noites * (tarifa + 2*15000) -> valor_total inclui 60 000 Kz de extra
        rDeluxe.ValorTotal.Should().BeGreaterThanOrEqualTo(2 * 240000m + 60000m);

        // 6) Voucher mostra configuração das camas
        var html = await voucher.RenderizarHtmlAsync(rDeluxe, "pt", "a5");
        html.Should().Contain("Quarto 1: 2 camas twin | Quarto 2: 1 cama queen");

        // 5) Catálogo público filtra por quartos de dormir e comodidade
        var client = _factory.CreateClient();
        var filtrados = await client.GetFromJsonAsync<JsonElement[]>("/api/public/quartos?quartos_dormir=2&comodidades=jacuzzi");
        filtrados.Should().NotBeNull();
        filtrados!.Should().HaveCount(1);
        filtrados![0].GetProperty("designacao").GetString().Should().Be("Deluxe Suite");
    }

    [Fact]
    public async Task Secao15_JoolBoutiqueViagensEventos_EInbox()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ReservasDbContext>();
        var resSvc = scope.ServiceProvider.GetRequiredService<ReservasService>();
        var client = _factory.CreateClient();

        var prod = await db.JoolProdutos.FirstAsync();
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        // 1) Encomenda Jool com data < 48h rejeitada
        var rMenor48 = await client.PostAsJsonAsync("/api/public/jool/encomendas", new
        {
            nome = "Ana Teste",
            telefone = "+244 923 111 222",
            email = "ana@teste.ao",
            tipo_entrega = "levantamento",
            data_pretendida = hoje.AddDays(1),
            consentimento = true,
            itens = new[] { new { id_produto = prod.IdProduto, quantidade = 2 } }
        });
        rMenor48.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 2) Preço calculado exclusivamente no servidor
        var rJoolOk = await client.PostAsJsonAsync("/api/public/jool/encomendas", new
        {
            nome = "Ana Teste",
            telefone = "+244 923 111 222",
            email = "ana@teste.ao",
            tipo_entrega = "levantamento",
            data_pretendida = hoje.AddDays(3),
            consentimento = true,
            itens = new[] { new { id_produto = prod.IdProduto, quantidade = 2, preco_unitario = 1 } }
        });
        rJoolOk.StatusCode.Should().Be(HttpStatusCode.Created);
        var joolJson = await rJoolOk.Content.ReadFromJsonAsync<JsonElement>();
        joolJson.GetProperty("codigo").GetString().Should().StartWith("JOOL-");
        joolJson.GetProperty("total").GetDecimal().Should().Be(prod.Preco * 2);

        // 3) Marcação boutique com > 10 pessoas rejeitada
        var rBtq11 = await client.PostAsJsonAsync("/api/public/boutique/marcacoes", new
        {
            nome = "Bruno Teste",
            telefone = "+244 923 222 333",
            email = "bruno@teste.ao",
            data_hora = DateTime.UtcNow.AddDays(3),
            n_pessoas = 11,
            tipo = "degustacao",
            consentimento = true
        });
        rBtq11.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 4) Pedido de evento acima da capacidade sugere sala maior
        var salaPequena = await db.EventoSalas.FirstAsync(s => s.Nome == "Tokyo");
        var rEvtCap = await client.PostAsJsonAsync("/api/public/eventos/pedidos", new
        {
            nome = "Carlos Eventos",
            telefone = "+244 923 333 444",
            email = "carlos@empresa.ao",
            tipo_evento = "conferencia",
            id_sala = salaPequena.IdSala,
            formato = "teatro",
            data_evento = hoje.AddDays(14),
            hora_inicio = "09:00:00",
            hora_fim = "17:00:00",
            n_pessoas = 100,
            servicos = new[] { "planeamento" },
            consentimento = true
        });
        rEvtCap.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var evtErr = await rEvtCap.Content.ReadFromJsonAsync<JsonElement>();
        evtErr.GetProperty("detail").GetString().Should().Contain("Beirut");

        // 5) Pedido sem consentimento rejeitado
        var rSemCons = await client.PostAsJsonAsync("/api/public/viagens/pedidos", new
        {
            nome = "Diana Viagem",
            telefone = "+244 923 444 555",
            email = "diana@teste.ao",
            servicos = new[] { "planeamento" },
            destino = "Kalandula",
            n_viajantes = 2,
            consentimento = false
        });
        rSemCons.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // 6) Honeypot preenchido descarta o pedido sem erro visível e sem gravar na BD
        var antesViagens = await db.ViagensPedidos.CountAsync();
        var rBot = await client.PostAsJsonAsync("/api/public/viagens/pedidos", new
        {
            nome = "Bot Spam",
            telefone = "+244 923 000 000",
            email = "bot@spam.com",
            servicos = new[] { "planeamento" },
            destino = "Spam",
            n_viajantes = 1,
            consentimento = true,
            website = "http://spam.example.com"
        });
        rBot.StatusCode.Should().Be(HttpStatusCode.OK);
        (await db.ViagensPedidos.CountAsync()).Should().Be(antesViagens);

        // 7) Códigos JOOL, BTQ, VIA e EVT únicos sob pedidos simultâneos (scopes concorrentes)
        var ano = DateTime.UtcNow.Year;
        Task<string> GerarConcorrente(string pref) => Task.Run(async () =>
        {
            using var s = _factory.Services.CreateScope();
            return await s.ServiceProvider.GetRequiredService<ReservasService>().GerarCodigoSequencialAsync(pref, ano);
        });
        var codigos = await Task.WhenAll(
            GerarConcorrente("JOOL"),
            GerarConcorrente("JOOL"),
            GerarConcorrente("BTQ"),
            GerarConcorrente("VIA"),
            GerarConcorrente("EVT"));
        codigos.Distinct().Should().HaveCount(5);

        // 8) Transição inválida na caixa de entrada devolve erro
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new { username = "recepcao1", password = "recepcao123" });
        var token = (await loginResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var enc = await db.JoolEncomendas.FirstAsync();
        var rInvTrans = await client.PatchAsJsonAsync($"/api/reservas/site-inbox/jool/{enc.IdEncomenda}/estado", new
        {
            estado = "entregue"
        });
        rInvTrans.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Secao16_TiposQuartoFotos_EEventoSalasRoomCapacity()
    {
        var client = _factory.CreateClient();

        // 1) GET /api/public/tipos-quarto devolve fotos únicas (sem duplicados por hash)
        var tipos = await client.GetFromJsonAsync<JsonElement[]>("/api/public/tipos-quarto");
        tipos.Should().NotBeNull();
        tipos!.Length.Should().Be(6);
        foreach (var tipo in tipos)
        {
            var fotos = tipo.GetProperty("fotos").EnumerateArray().ToList();
            fotos.Should().NotBeEmpty();
            var hashes = fotos.Select(f => f.GetProperty("hash_conteudo").GetString()).ToList();
            hashes.Distinct().Should().HaveCount(fotos.Count);
        }

        var primeiroTipoId = tipos[0].GetProperty("id_tipo").GetInt32();

        // 2) Upload de foto única funciona e duplicado (mesmo SHA-256) é rejeitado com 409
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new { username = "gestor1", password = "gestor123" });
        var token = (await loginResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var bytesImagem = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03, 0x04 };
        using var form1 = new MultipartFormDataContent();
        form1.Add(new ByteArrayContent(bytesImagem), "ficheiros", "teste-galeria.png");
        var upload1 = await client.PostAsync($"/api/reservas/tipos-quarto/{primeiroTipoId}/fotos", form1);
        upload1.StatusCode.Should().Be(HttpStatusCode.OK);
        var tipoAtualizado = await upload1.Content.ReadFromJsonAsync<JsonElement>();
        var novaFotoId = tipoAtualizado.GetProperty("fotos").EnumerateArray()
            .Last().GetProperty("id_foto").GetInt32();

        using var formDup = new MultipartFormDataContent();
        formDup.Add(new ByteArrayContent(bytesImagem), "ficheiros", "teste-galeria-dup.png");
        var uploadDup = await client.PostAsync($"/api/reservas/tipos-quarto/{primeiroTipoId}/fotos", formDup);
        uploadDup.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var dupErr = await uploadDup.Content.ReadFromJsonAsync<JsonElement>();
        dupErr.GetProperty("detail").GetString().Should().Contain("Esta foto já existe neste tipo de quarto");

        // Limpar foto de teste
        var delResp = await client.DeleteAsync($"/api/reservas/tipos-quarto/{primeiroTipoId}/fotos/{novaFotoId}");
        delResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // 3) Seed de salas de eventos coincide com RoomCapacity.png
        var salas = await client.GetFromJsonAsync<JsonElement[]>("/api/public/eventos/salas");
        salas.Should().NotBeNull();
        var beirut = salas!.First(s => s.GetProperty("nome").GetString() == "Beirut");
        beirut.GetProperty("area_m2").GetDecimal().Should().Be(306m);
        beirut.GetProperty("capacidades").GetProperty("teatro").GetInt32().Should().Be(290);
        beirut.GetProperty("capacidades").GetProperty("banquete").GetInt32().Should().Be(220);

        var tokyo = salas!.First(s => s.GetProperty("nome").GetString() == "Tokyo");
        tokyo.GetProperty("area_m2").GetDecimal().Should().Be(75m);
        tokyo.GetProperty("capacidades").GetProperty("teatro").GetInt32().Should().Be(40);
    }
}
