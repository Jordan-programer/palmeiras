using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HotelGest.Auth.Data;
using HotelGest.Auth.Entities;
using HotelGest.Core.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace HotelGest.Auth.Services;

public sealed record LoginRequestDto(string username, string password);

public sealed record UtilizadorInfoDto(
    int id_utilizador,
    int? id_funcionario,
    string username,
    string? nome_funcionario,
    string perfil,
    string modulo_acesso,
    string rota_inicial,
    DateTime? ultimo_login);

public sealed record LoginResponseDto(
    string access_token,
    string token_type,
    UtilizadorInfoDto utilizador,
    Dictionary<string, string> rotas_por_perfil);

public static class RotasPorPerfil
{
    public static readonly Dictionary<string, string> Mapa = new()
    {
        ["administrador"] = "/admin",
        ["recepcionista"] = "/reservas",
        ["gestor"] = "/reservas",
        ["empregado_mesa"] = "/restaurante",
        ["cozinha"] = "/restaurante",
        ["governanta"] = "/housekeeping",
        ["limpeza"] = "/housekeeping",
        ["tecnico_manutencao"] = "/housekeeping",
        ["gestor_rh"] = "/rh-financeiro",
        ["contabilista"] = "/rh-financeiro"
    };

    public static string Obter(string perfil) => Mapa.GetValueOrDefault(perfil, "/login");
}

public sealed class AuthService
{
    private readonly AuthDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<Utilizador> _hasher = new();

    private static readonly ConcurrentDictionary<string, (int Count, DateTime? BlockedUntil)> FailedAttempts = new();

    public AuthService(AuthDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto req, CancellationToken ct = default)
    {
        var username = (req.username ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(req.password))
            throw new DomainException(400, "Introduza o nome de utilizador e a palavra-passe.");

        if (FailedAttempts.TryGetValue(username, out var entry) && entry.BlockedUntil.HasValue)
        {
            if (DateTime.UtcNow < entry.BlockedUntil.Value)
            {
                var mins = Math.Max(1, (int)Math.Ceiling((entry.BlockedUntil.Value - DateTime.UtcNow).TotalMinutes));
                throw new DomainException(429, $"Conta temporariamente bloqueada. Tente dentro de {mins} minuto(s).");
            }
            FailedAttempts.TryRemove(username, out _);
        }

        var user = await _db.Utilizadores
            .Include(u => u.Perfil)
            .Include(u => u.Funcionario)
            .FirstOrDefaultAsync(u => u.Username == username, ct);

        if (user is null || _hasher.VerifyHashedPassword(user, user.PasswordHash, req.password) == PasswordVerificationResult.Failed)
        {
            RegisterFailure(username);
            throw new DomainException(401, "Nome de utilizador ou palavra-passe incorrectos.");
        }

        if (!user.Activo)
            throw new DomainException(403, "Esta conta encontra-se desactivada.");

        FailedAttempts.TryRemove(username, out _);
        user.UltimoLogin = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var token = GenerateJwt(user);
        var info = new UtilizadorInfoDto(
            user.IdUtilizador,
            user.IdFuncionario,
            user.Username,
            user.Funcionario?.Nome ?? user.Username,
            user.Perfil.Nome,
            user.Perfil.ModuloAcesso,
            RotasPorPerfil.Obter(user.Perfil.Nome),
            user.UltimoLogin);

        return new LoginResponseDto(token, "bearer", info, RotasPorPerfil.Mapa);
    }

    public async Task<UtilizadorInfoDto> ObterMeAsync(int idUtilizador, CancellationToken ct = default)
    {
        var user = await _db.Utilizadores
            .Include(u => u.Perfil)
            .Include(u => u.Funcionario)
            .FirstOrDefaultAsync(u => u.IdUtilizador == idUtilizador && u.Activo, ct);

        if (user is null)
            throw new DomainException(401, "Utilizador inactivo ou inexistente.");

        return new UtilizadorInfoDto(
            user.IdUtilizador,
            user.IdFuncionario,
            user.Username,
            user.Funcionario?.Nome ?? user.Username,
            user.Perfil.Nome,
            user.Perfil.ModuloAcesso,
            RotasPorPerfil.Obter(user.Perfil.Nome),
            user.UltimoLogin);
    }

    private void RegisterFailure(string username)
    {
        var maxTentativas = int.TryParse(_config["Auth:MaxTentativasLogin"], out var m) ? m : 5;
        var bloqueioMin = int.TryParse(_config["Auth:BloqueioMinutos"], out var b) ? b : 5;

        FailedAttempts.AddOrUpdate(
            username,
            _ => (1, null),
            (_, prev) =>
            {
                var count = prev.Count + 1;
                DateTime? blocked = count >= maxTentativas ? DateTime.UtcNow.AddMinutes(bloqueioMin) : null;
                return (count, blocked);
            });
    }

    private string GenerateJwt(Utilizador user)
    {
        var secret = _config["Jwt:Secret"] ?? "palmeiras-suite-hotel-dev-secret-change-in-production-32chars";
        var expireMin = int.TryParse(_config["Jwt:ExpireMinutes"], out var e) ? e : 480;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new("id_utilizador", user.IdUtilizador.ToString()),
            new("username", user.Username),
            new("perfil", user.Perfil.Nome),
            new("modulo_acesso", user.Perfil.ModuloAcesso),
            new(ClaimTypes.Role, user.Perfil.Nome),
            new(ClaimTypes.NameIdentifier, user.IdUtilizador.ToString())
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expireMin),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
