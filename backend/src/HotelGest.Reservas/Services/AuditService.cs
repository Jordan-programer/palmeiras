using System.Text.Json;
using HotelGest.Reservas.Data;
using HotelGest.Reservas.Entities;

namespace HotelGest.Reservas.Services;

public sealed class AuditService
{
    private readonly ReservasDbContext _db;

    public AuditService(ReservasDbContext db) => _db = db;

    public void Registar(
        int? idUtilizador,
        string accao,
        string entidade,
        int? idEntidade = null,
        object? antes = null,
        object? depois = null,
        string? ip = null)
    {
        _db.LogsAuditoria.Add(new LogAuditoria
        {
            IdUtilizador = idUtilizador,
            Accao = accao,
            Entidade = entidade,
            IdEntidade = idEntidade,
            AntesJson = antes is not null ? JsonSerializer.Serialize(antes) : null,
            DepoisJson = depois is not null ? JsonSerializer.Serialize(depois) : null,
            DataHora = DateTime.UtcNow,
            Ip = ip
        });
    }

    public static string MascararDocumento(string? doc)
    {
        if (string.IsNullOrWhiteSpace(doc) || doc.Length <= 4) return "****";
        return $"{doc[..3]}{new string('*', Math.Max(2, doc.Length - 5))}{doc[^2..]}";
    }

    public static string MascararTelefone(string? tel)
    {
        if (string.IsNullOrWhiteSpace(tel) || tel.Length <= 4) return "****";
        return $"{tel[..4]}{new string('*', Math.Max(3, tel.Length - 7))}{tel[^3..]}";
    }

    public static string MascararNomePublico(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return "•••";
        var partes = nome.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 1) return $"{partes[0][0]}•••";
        return $"{partes[0][0]}••• {partes[^1][0]}•••";
    }
}
