using HotelGest.Auth.Data;
using HotelGest.Auth.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Auth.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Autenticação")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly AuthDbContext _db;

    public AuthController(AuthService auth, AuthDbContext db)
    {
        _auth = auth;
        _db = db;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto req, CancellationToken ct)
        => Ok(await _auth.LoginAsync(req, ct));

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UtilizadorInfoDto>> Me(CancellationToken ct)
    {
        var idClaim = User.FindFirst("id_utilizador")?.Value;
        if (!int.TryParse(idClaim, out var idUtilizador))
            return Unauthorized(new { detail = "Sessão inválida." });

        return Ok(await _auth.ObterMeAsync(idUtilizador, ct));
    }

    [Authorize(Roles = "administrador")]
    [HttpGet("perfis")]
    public async Task<IActionResult> ListarPerfis(CancellationToken ct)
    {
        var perfis = await _db.Perfis
            .OrderBy(p => p.IdPerfil)
            .Select(p => new { id_perfil = p.IdPerfil, nome = p.Nome, modulo_acesso = p.ModuloAcesso })
            .ToListAsync(ct);
        return Ok(perfis);
    }
}
