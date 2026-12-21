using HotelGest.Auth.Entities;
using HotelGest.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Auth.Data;

public sealed class AuthDbContext : DbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }

    public DbSet<Funcionario> Funcionarios => Set<Funcionario>();
    public DbSet<Perfil> Perfis => Set<Perfil>();
    public DbSet<Utilizador> Utilizadores => Set<Utilizador>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime2(0)");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(DbSchemas.Auth);

        modelBuilder.Entity<Funcionario>(e =>
        {
            e.ToTable("funcionario", DbSchemas.Rh);
            e.Property(x => x.Nome).HasMaxLength(150).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Email).HasMaxLength(200).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Estado).HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Perfil>(e =>
        {
            e.ToTable("perfil", DbSchemas.Auth);
            e.Property(x => x.Nome).HasMaxLength(50);
            e.Property(x => x.ModuloAcesso).HasMaxLength(50);
            e.HasIndex(x => x.Nome).IsUnique();
        });

        modelBuilder.Entity<Utilizador>(e =>
        {
            e.ToTable("utilizador", DbSchemas.Auth);
            e.Property(x => x.Username).HasMaxLength(60).UseCollation("Latin1_General_100_CI_AI");
            e.HasIndex(x => x.Username).IsUnique();
            e.HasOne(x => x.Perfil)
                .WithMany(p => p.Utilizadores)
                .HasForeignKey(x => x.IdPerfil)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Funcionario)
                .WithMany()
                .HasForeignKey(x => x.IdFuncionario)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
