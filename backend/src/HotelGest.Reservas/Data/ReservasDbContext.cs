using HotelGest.Auth.Entities;
using HotelGest.Core.Data;
using HotelGest.Core.Events;
using HotelGest.Reservas.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelGest.Reservas.Data;

public sealed class ReservasDbContext : DbContext
{
    public ReservasDbContext(DbContextOptions<ReservasDbContext> options) : base(options) { }

    public DbSet<ConfiguracaoHotel> Configuracoes => Set<ConfiguracaoHotel>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<RestricaoCliente> Restricoes => Set<RestricaoCliente>();
    public DbSet<TipoQuarto> TiposQuarto => Set<TipoQuarto>();
    public DbSet<TipoQuartoFoto> TipoQuartoFotos => Set<TipoQuartoFoto>();
    public DbSet<Comodidade> Comodidades => Set<Comodidade>();
    public DbSet<TipoQuartoComodidade> TipoQuartoComodidades => Set<TipoQuartoComodidade>();
    public DbSet<Tarifa> Tarifas => Set<Tarifa>();
    public DbSet<Quarto> Quartos => Set<Quarto>();
    public DbSet<Reserva> Reservas => Set<Reserva>();
    public DbSet<ReservaCrianca> ReservaCriancas => Set<ReservaCrianca>();
    public DbSet<Hospedagem> Hospedagens => Set<Hospedagem>();
    public DbSet<HospedeAcompanhante> Acompanhantes => Set<HospedeAcompanhante>();
    public DbSet<Pagamento> Pagamentos => Set<Pagamento>();
    public DbSet<LogAuditoria> LogsAuditoria => Set<LogAuditoria>();
    public DbSet<FechoCaixa> FechosCaixa => Set<FechoCaixa>();
    public DbSet<IndicadorDiario> IndicadoresDiarios => Set<IndicadorDiario>();
    public DbSet<FechoDia> FechosDia => Set<FechoDia>();
    public DbSet<ContadorCodigo> ContadoresCodigo => Set<ContadorCodigo>();
    public DbSet<ChaveIdempotencia> ChavesIdempotencia => Set<ChaveIdempotencia>();
    public DbSet<EventoIntegracao> EventosIntegracao => Set<EventoIntegracao>();
    public DbSet<NewsletterSubscricao> Newsletters => Set<NewsletterSubscricao>();
    public DbSet<MensagemContacto> MensagensContacto => Set<MensagemContacto>();
    public DbSet<JoolProduto> JoolProdutos => Set<JoolProduto>();
    public DbSet<JoolEncomenda> JoolEncomendas => Set<JoolEncomenda>();
    public DbSet<JoolEncomendaItem> JoolEncomendaItens => Set<JoolEncomendaItem>();
    public DbSet<BoutiqueMarcacao> BoutiqueMarcacoes => Set<BoutiqueMarcacao>();
    public DbSet<ViagemPedido> ViagensPedidos => Set<ViagemPedido>();
    public DbSet<EventoSala> EventoSalas => Set<EventoSala>();
    public DbSet<EventoSalaCapacidade> EventoSalaCapacidades => Set<EventoSalaCapacidade>();
    public DbSet<EventoPedido> EventoPedidos => Set<EventoPedido>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime2(0)");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(DbSchemas.Reservas);

        // Referência ao stub rh.funcionario (gerido pelas migrações do módulo Auth/RH)
        modelBuilder.Entity<Funcionario>(e =>
        {
            e.ToTable("funcionario", DbSchemas.Rh, t => t.ExcludeFromMigrations());
        });

        modelBuilder.Entity<ConfiguracaoHotel>(e =>
        {
            e.ToTable("configuracao_hotel", DbSchemas.Reservas);
        });

        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("cliente", DbSchemas.Reservas);
            e.Property(x => x.Nome).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Email).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.DataRegisto).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.BiPassaporte).IsUnique();
        });

        modelBuilder.Entity<RestricaoCliente>(e =>
        {
            e.ToTable("restricao_cliente", DbSchemas.Reservas);
            e.Property(x => x.Data).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne(x => x.Cliente)
                .WithMany(c => c.Restricoes)
                .HasForeignKey(x => x.IdCliente)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<TipoQuarto>(e =>
        {
            e.ToTable("tipo_quarto", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_tipo_quarto_capacidade", "[capacidade] >= 1");
                t.HasCheckConstraint("CK_tipo_quarto_max_hospedes", "[max_hospedes] >= [capacidade]");
                t.HasCheckConstraint("CK_tipo_quarto_quartos_dormir", "[n_quartos_dormir] >= 1");
                t.HasCheckConstraint("CK_tipo_quarto_casas_banho", "[n_casas_banho] >= 1");
                t.HasCheckConstraint("CK_tipo_quarto_area", "[area_m2] > 0");
                t.HasCheckConstraint("CK_tipo_quarto_camas_json", "ISJSON([camas_json]) = 1");
                t.HasCheckConstraint("CK_tipo_quarto_galeria_json", "ISJSON([galeria_json]) = 1");
            });
            e.Property(x => x.AreaM2).HasColumnType("decimal(5,1)");
            e.HasIndex(x => x.Designacao).IsUnique();
        });

        modelBuilder.Entity<TipoQuartoFoto>(e =>
        {
            e.ToTable("tipo_quarto_foto", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_tipo_quarto_foto_cat", "[categoria] IN ('quarto', 'casa_de_banho', 'sala', 'varanda', 'vista', 'outra')");
            });
            e.Property(x => x.HashConteudo).HasColumnType("char(64)");
            e.HasIndex(x => new { x.IdTipo, x.Caminho }).IsUnique();
            e.HasIndex(x => new { x.IdTipo, x.HashConteudo }).IsUnique();
            e.HasOne(x => x.TipoQuarto)
                .WithMany(t => t.Fotos)
                .HasForeignKey(x => x.IdTipo)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Comodidade>(e =>
        {
            e.ToTable("comodidade", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_comodidade_categoria", "[categoria] IN ('conforto', 'cozinha', 'tecnologia', 'vista', 'acesso')");
            });
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        modelBuilder.Entity<TipoQuartoComodidade>(e =>
        {
            e.ToTable("tipo_quarto_comodidade", DbSchemas.Reservas);
            e.HasKey(x => new { x.IdTipo, x.IdComodidade });
            e.HasOne(x => x.TipoQuarto)
                .WithMany(t => t.TipoQuartoComodidades)
                .HasForeignKey(x => x.IdTipo)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Comodidade)
                .WithMany(c => c.TipoQuartoComodidades)
                .HasForeignKey(x => x.IdComodidade)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Tarifa>(e =>
        {
            e.ToTable("tarifa", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_tarifa_preco", "[preco_noite] >= 0");
                t.HasCheckConstraint("CK_tarifa_datas", "[data_fim] >= [data_inicio]");
                t.HasCheckConstraint("CK_tarifa_epoca", "[epoca] IN ('baixa', 'alta')");
            });
            e.HasOne(x => x.TipoQuarto)
                .WithMany(tq => tq.Tarifas)
                .HasForeignKey(x => x.IdTipo)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Quarto>(e =>
        {
            e.ToTable("quarto", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_quarto_estado", "[estado] IN ('livre', 'ocupado', 'por_limpar', 'manutencao')");
            });
            e.HasIndex(x => x.Numero).IsUnique();
            e.HasIndex(x => x.Estado).HasDatabaseName("ix_quarto_estado");
            e.HasOne(x => x.TipoQuarto)
                .WithMany(tq => tq.Quartos)
                .HasForeignKey(x => x.IdTipo)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Reserva>(e =>
        {
            e.ToTable("reserva", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_reserva_datas", "[data_saida] > [data_entrada]");
                t.HasCheckConstraint("CK_reserva_adultos", "[n_adultos] >= 1");
                t.HasCheckConstraint("CK_reserva_criancas", "[n_criancas] >= 0");
                t.HasCheckConstraint("CK_reserva_valor", "[valor_total] >= 0");
                t.HasCheckConstraint("CK_reserva_estado", "[estado] IN ('pendente', 'confirmada', 'cancelada', 'em_curso', 'concluida', 'no_show')");
                t.HasCheckConstraint("CK_reserva_origem", "[origem] IN ('site', 'recepcao', 'telefone', 'empresa')");
                t.HasCheckConstraint("CK_reserva_pref_json", "[preferencias_json] IS NULL OR ISJSON([preferencias_json]) = 1");
                t.HasCheckConstraint("CK_reserva_noites_json", "[detalhe_noites_json] IS NULL OR ISJSON([detalhe_noites_json]) = 1");
            });
            e.Property(x => x.DataCriacao).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[idempotency_key] IS NOT NULL");
            e.HasIndex(x => new { x.IdQuarto, x.DataEntrada, x.DataSaida }).HasDatabaseName("ix_reserva_quarto_datas");
            e.HasIndex(x => x.Estado).HasDatabaseName("ix_reserva_estado");
            e.HasIndex(x => x.IdCliente).HasDatabaseName("ix_reserva_cliente");
            e.HasIndex(x => x.DataEntrada).HasDatabaseName("ix_reserva_entrada");

            e.HasOne(x => x.Cliente)
                .WithMany(c => c.Reservas)
                .HasForeignKey(x => x.IdCliente)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Quarto)
                .WithMany(q => q.Reservas)
                .HasForeignKey(x => x.IdQuarto)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Funcionario>()
                .WithMany()
                .HasForeignKey(x => x.IdFuncionario)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ReservaCrianca>(e =>
        {
            e.ToTable("reserva_crianca", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_reserva_crianca_idade", "[idade] >= 0 AND [idade] <= 17");
            });
            e.HasOne(x => x.Reserva)
                .WithMany(r => r.Criancas)
                .HasForeignKey(x => x.IdReserva)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Hospedagem>(e =>
        {
            e.ToTable("hospedagem", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_hospedagem_estado", "[estado] IN ('activa', 'encerrada')");
                t.HasCheckConstraint("CK_hospedagem_caucao", "[caucao_valor] >= 0");
                t.HasCheckConstraint("CK_hospedagem_taxas", "[taxa_checkin_antecipado] >= 0 AND [taxa_checkout_tardio] >= 0");
            });
            e.Property(x => x.DataCheckin).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Estado).HasDatabaseName("ix_hospedagem_estado");
            e.HasIndex(x => x.IdQuarto)
                .IsUnique()
                .HasDatabaseName("UQ_hospedagem_quarto_activo")
                .HasFilter("[estado] = 'activa'");

            e.HasOne(x => x.Reserva)
                .WithMany()
                .HasForeignKey(x => x.IdReserva)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Cliente)
                .WithMany(c => c.Hospedagens)
                .HasForeignKey(x => x.IdCliente)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Quarto)
                .WithMany(q => q.Hospedagens)
                .HasForeignKey(x => x.IdQuarto)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Funcionario>()
                .WithMany()
                .HasForeignKey(x => x.IdFuncionario)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<HospedeAcompanhante>(e =>
        {
            e.ToTable("hospede_acompanhante", DbSchemas.Reservas);
            e.Property(x => x.Nome).UseCollation("Latin1_General_100_CI_AI");
            e.HasOne(x => x.Hospedagem)
                .WithMany(h => h.Acompanhantes)
                .HasForeignKey(x => x.IdHospedagem)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Pagamento>(e =>
        {
            e.ToTable("pagamento", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_pagamento_valor", "[valor] >= 0");
                t.HasCheckConstraint("CK_pagamento_metodo", "[metodo] IN ('numerario', 'tpa', 'transferencia')");
                t.HasCheckConstraint("CK_pagamento_tipo", "[tipo] IN ('sinal', 'final', 'reembolso', 'penalizacao')");
                t.HasCheckConstraint("CK_pagamento_estado", "[estado] IN ('confirmado', 'validado', 'por_validar', 'estornado')");
            });
            e.Property(x => x.DataPagamento).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.NumeroComprovativo).IsUnique().HasFilter("[numero_comprovativo] IS NOT NULL");

            e.HasOne(x => x.Reserva)
                .WithMany(r => r.Pagamentos)
                .HasForeignKey(x => x.IdReserva)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Hospedagem)
                .WithMany(h => h.Pagamentos)
                .HasForeignKey(x => x.IdHospedagem)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Funcionario>()
                .WithMany()
                .HasForeignKey(x => x.IdFuncionario)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<LogAuditoria>(e =>
        {
            e.ToTable("log_auditoria", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_log_antes_json", "[antes_json] IS NULL OR ISJSON([antes_json]) = 1");
                t.HasCheckConstraint("CK_log_depois_json", "[depois_json] IS NULL OR ISJSON([depois_json]) = 1");
            });
            e.Property(x => x.DataHora).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<FechoCaixa>(e =>
        {
            e.ToTable("fecho_caixa", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_fecho_caixa_totais", "[total_numerario] >= 0 AND [total_tpa] >= 0 AND [total_transferencia] >= 0 AND [total_declarado] >= 0");
            });
            e.HasOne<Funcionario>()
                .WithMany()
                .HasForeignKey(x => x.IdFuncionario)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<IndicadorDiario>(e =>
        {
            e.ToTable("indicador_diario", DbSchemas.Reservas);
            e.HasIndex(x => x.Data).IsUnique();
        });

        modelBuilder.Entity<FechoDia>(e =>
        {
            e.ToTable("fecho_dia", DbSchemas.Reservas);
            e.Property(x => x.ExecutadoEm).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Data).IsUnique();
        });

        modelBuilder.Entity<ContadorCodigo>(e =>
        {
            e.ToTable("contador_codigo", DbSchemas.Reservas);
            e.HasKey(x => new { x.Prefixo, x.Ano });
        });

        modelBuilder.Entity<ChaveIdempotencia>(e =>
        {
            e.ToTable("chave_idempotencia", DbSchemas.Reservas);
            e.Property(x => x.CriadoEm).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<EventoIntegracao>(e =>
        {
            e.ToTable("evento_integracao", DbSchemas.Reservas, t =>
            {
                t.HasCheckConstraint("CK_evento_payload_json", "ISJSON([payload_json]) = 1");
            });
            e.Property(x => x.CriadoEm).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Tipo);
            e.HasIndex(x => x.Processado);
        });

        modelBuilder.Entity<NewsletterSubscricao>(e =>
        {
            e.ToTable("newsletter_subscricao", DbSchemas.Public);
            e.Property(x => x.Email).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Data).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<MensagemContacto>(e =>
        {
            e.ToTable("mensagem_contacto", DbSchemas.Public);
            e.Property(x => x.Nome).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Email).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Data).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<JoolProduto>(e =>
        {
            e.ToTable("jool_produto", DbSchemas.Public, t =>
            {
                t.HasCheckConstraint("CK_jool_produto_cat", "[categoria] IN ('caixa', 'colecao_oferta', 'sazonal')");
                t.HasCheckConstraint("CK_jool_produto_preco", "[preco] >= 0");
                t.HasCheckConstraint("CK_jool_produto_pecas", "[n_pecas] >= 1");
            });
        });

        modelBuilder.Entity<JoolEncomenda>(e =>
        {
            e.ToTable("jool_encomenda", DbSchemas.Public, t =>
            {
                t.HasCheckConstraint("CK_jool_encomenda_entrega", "[tipo_entrega] IN ('levantamento', 'entrega')");
                t.HasCheckConstraint("CK_jool_encomenda_estado", "[estado] IN ('nova', 'confirmada', 'em_preparacao', 'pronta', 'entregue', 'cancelada')");
                t.HasCheckConstraint("CK_jool_encomenda_total", "[total] >= 0");
            });
            e.Property(x => x.Nome).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Email).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.DataCriacao).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[idempotency_key] IS NOT NULL");
        });

        modelBuilder.Entity<JoolEncomendaItem>(e =>
        {
            e.ToTable("jool_encomenda_item", DbSchemas.Public, t =>
            {
                t.HasCheckConstraint("CK_jool_item_qtd", "[quantidade] >= 1");
                t.HasCheckConstraint("CK_jool_item_preco", "[preco_unitario] >= 0");
            });
            e.HasOne(x => x.Encomenda).WithMany(x => x.Itens).HasForeignKey(x => x.IdEncomenda).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Produto).WithMany().HasForeignKey(x => x.IdProduto).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<BoutiqueMarcacao>(e =>
        {
            e.ToTable("boutique_marcacao", DbSchemas.Public, t =>
            {
                t.HasCheckConstraint("CK_boutique_pessoas", "[n_pessoas] >= 1 AND [n_pessoas] <= 10");
                t.HasCheckConstraint("CK_boutique_tipo", "[tipo] IN ('visita', 'degustacao')");
                t.HasCheckConstraint("CK_boutique_estado", "[estado] IN ('nova', 'confirmada', 'realizada', 'cancelada', 'nao_compareceu')");
            });
            e.Property(x => x.Nome).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Email).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.DataCriacao).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[idempotency_key] IS NOT NULL");
        });

        modelBuilder.Entity<ViagemPedido>(e =>
        {
            e.ToTable("viagem_pedido", DbSchemas.Public, t =>
            {
                t.HasCheckConstraint("CK_viagem_viajantes", "[n_viajantes] >= 1");
                t.HasCheckConstraint("CK_viagem_servicos", "ISJSON([servicos_json]) = 1");
                t.HasCheckConstraint("CK_viagem_estado", "[estado] IN ('novo', 'em_contacto', 'proposta_enviada', 'fechado', 'cancelado')");
            });
            e.Property(x => x.Nome).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Email).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.DataCriacao).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[idempotency_key] IS NOT NULL");
        });

        modelBuilder.Entity<EventoSala>(e =>
        {
            e.ToTable("evento_sala", DbSchemas.Public);
            e.Property(x => x.AreaM2).HasColumnType("decimal(6,1)");
            e.HasIndex(x => x.Nome).IsUnique();
        });

        modelBuilder.Entity<EventoSalaCapacidade>(e =>
        {
            e.ToTable("evento_sala_capacidade", DbSchemas.Public, t =>
            {
                t.HasCheckConstraint("CK_evento_cap_formato", "[formato] IN ('teatro', 'escola', 'em_u', 'banquete', 'cocktail')");
                t.HasCheckConstraint("CK_evento_cap_val", "[capacidade] >= 1");
            });
            e.HasOne(x => x.Sala).WithMany(s => s.Capacidades).HasForeignKey(x => x.IdSala).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<EventoPedido>(e =>
        {
            e.ToTable("evento_pedido", DbSchemas.Public, t =>
            {
                t.HasCheckConstraint("CK_evento_pessoas", "[n_pessoas] >= 1");
                t.HasCheckConstraint("CK_evento_servicos", "ISJSON([servicos_json]) = 1");
                t.HasCheckConstraint("CK_evento_estado", "[estado] IN ('novo', 'em_analise', 'proposta_enviada', 'confirmado', 'cancelado')");
            });
            e.Property(x => x.Nome).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.Email).UseCollation("Latin1_General_100_CI_AI");
            e.Property(x => x.DataCriacao).HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasIndex(x => x.IdempotencyKey).IsUnique().HasFilter("[idempotency_key] IS NOT NULL");
            e.HasOne(x => x.Sala).WithMany().HasForeignKey(x => x.IdSala).OnDelete(DeleteBehavior.NoAction);
        });
    }
}
