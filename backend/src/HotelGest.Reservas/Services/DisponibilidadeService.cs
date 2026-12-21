using HotelGest.Core.Exceptions;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Reservas.Services;

public sealed class DisponibilidadeService
{
    public static readonly string[] EstadosActivos = ["pendente", "confirmada", "em_curso"];

    private readonly ReservasDbContext _db;

    public DisponibilidadeService(ReservasDbContext db) => _db = db;

    public async Task<bool> VerificarSobreposicaoAsync(
        int idQuarto,
        DateOnly dataEntrada,
        DateOnly dataSaida,
        int? excluirReservaId = null,
        CancellationToken ct = default)
    {
        var query = _db.Reservas.AsNoTracking().Where(r =>
            r.IdQuarto == idQuarto &&
            EstadosActivos.Contains(r.Estado) &&
            r.DataEntrada < dataSaida &&
            r.DataSaida > dataEntrada);

        if (excluirReservaId.HasValue)
            query = query.Where(r => r.IdReserva != excluirReservaId.Value);

        if (await query.AnyAsync(ct))
            return true;

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        if (dataEntrada <= hoje && hoje < dataSaida)
        {
            var walkin = await _db.Hospedagens.AsNoTracking().AnyAsync(h =>
                h.IdQuarto == idQuarto && h.Estado == "activa" && h.IdReserva == null, ct);
            if (walkin) return true;
        }

        return false;
    }

    public async Task<List<Quarto>> ListarQuartosDisponiveisAsync(
        DateOnly dataEntrada,
        DateOnly dataSaida,
        int nHospedes = 1,
        int? idTipo = null,
        CancellationToken ct = default)
    {
        if (dataSaida <= dataEntrada)
            throw new DomainException(400, "A data de saída deve ser posterior à data de entrada.");

        var query = _db.Quartos
            .Include(q => q.TipoQuarto)
            .AsNoTracking()
            .Where(q =>
                q.Activo &&
                q.TipoQuarto.Activo &&
                q.Estado != "manutencao" &&
                (q.BloqueadoAte == null || q.BloqueadoAte < dataEntrada) &&
                q.TipoQuarto.MaxHospedes >= nHospedes);

        if (idTipo.HasValue)
            query = query.Where(q => q.IdTipo == idTipo.Value);

        var candidatos = await query
            .OrderBy(q => q.Andar)
            .ThenBy(q => q.Numero)
            .ToListAsync(ct);

        var livres = new List<Quarto>();
        foreach (var q in candidatos)
        {
            if (!await VerificarSobreposicaoAsync(q.IdQuarto, dataEntrada, dataSaida, null, ct))
                livres.Add(q);
        }
        return livres;
    }
}
