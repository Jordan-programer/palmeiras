using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelGest.Auth.Entities;

// ==============================================================================
// SUBSTITUIR PELA TABELA DO M4 (Recursos Humanos e Financeiro)
// Stub mínimo criado apenas para satisfazer as chaves estrangeiras id_funcionario.
// ==============================================================================
[Table("funcionario")]
public sealed class Funcionario
{
    [Key]
    [Column("id_funcionario")]
    public int IdFuncionario { get; set; }

    [Column("nome")]
    [MaxLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Column("email")]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Column("estado")]
    [MaxLength(30)]
    public string Estado { get; set; } = "activo";
}

[Table("perfil")]
public sealed class Perfil
{
    [Key]
    [Column("id_perfil")]
    public int IdPerfil { get; set; }

    [Column("nome")]
    [MaxLength(50)]
    public string Nome { get; set; } = string.Empty;

    [Column("modulo_acesso")]
    [MaxLength(50)]
    public string ModuloAcesso { get; set; } = string.Empty;

    public ICollection<Utilizador> Utilizadores { get; set; } = new List<Utilizador>();
}

[Table("utilizador")]
public sealed class Utilizador
{
    [Key]
    [Column("id_utilizador")]
    public int IdUtilizador { get; set; }

    [Column("id_funcionario")]
    public int? IdFuncionario { get; set; }

    [Column("username")]
    [MaxLength(60)]
    public string Username { get; set; } = string.Empty;

    [Column("password_hash")]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

    [Column("id_perfil")]
    public int IdPerfil { get; set; }

    [Column("activo")]
    public bool Activo { get; set; } = true;

    [Column("ultimo_login")]
    public DateTime? UltimoLogin { get; set; }

    [ForeignKey(nameof(IdPerfil))]
    public Perfil Perfil { get; set; } = null!;

    [ForeignKey(nameof(IdFuncionario))]
    public Funcionario? Funcionario { get; set; }
}
