IF OBJECT_ID(N'[reservas].[__EFMigrationsHistory_Reservas]') IS NULL
BEGIN
    IF SCHEMA_ID(N'reservas') IS NULL EXEC(N'CREATE SCHEMA [reservas];');
    CREATE TABLE [reservas].[__EFMigrationsHistory_Reservas] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory_Reservas] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    IF SCHEMA_ID(N'reservas') IS NULL EXEC(N'CREATE SCHEMA [reservas];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    IF SCHEMA_ID(N'publico') IS NULL EXEC(N'CREATE SCHEMA [publico];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[chave_idempotencia] (
        [chave] nvarchar(100) NOT NULL,
        [status_code] int NOT NULL,
        [resposta_json] nvarchar(max) NOT NULL,
        [criado_em] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_chave_idempotencia] PRIMARY KEY ([chave])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[cliente] (
        [id_cliente] int NOT NULL IDENTITY,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [bi_passaporte] nvarchar(30) NOT NULL,
        [nacionalidade] nvarchar(80) NOT NULL,
        [telefone] nvarchar(30) NOT NULL,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [data_registo] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [activo] bit NOT NULL,
        [tipo_documento] nvarchar(20) NOT NULL,
        [data_nascimento] date NULL,
        [cidade_residencia] nvarchar(100) NULL,
        [pais_residencia] nvarchar(80) NULL,
        [empresa] nvarchar(150) NULL,
        [nif] nvarchar(40) NULL,
        CONSTRAINT [PK_cliente] PRIMARY KEY ([id_cliente])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[configuracao_hotel] (
        [chave] nvarchar(80) NOT NULL,
        [valor] nvarchar(255) NOT NULL,
        [descricao] nvarchar(max) NOT NULL,
        [tipo] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_configuracao_hotel] PRIMARY KEY ([chave])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[contador_codigo] (
        [ano] int NOT NULL,
        [ultimo] int NOT NULL,
        CONSTRAINT [PK_contador_codigo] PRIMARY KEY ([ano])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[evento_integracao] (
        [id_evento] int NOT NULL IDENTITY,
        [tipo] nvarchar(80) NOT NULL,
        [payload_json] nvarchar(max) NOT NULL,
        [criado_em] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [processado] bit NOT NULL,
        CONSTRAINT [PK_evento_integracao] PRIMARY KEY ([id_evento]),
        CONSTRAINT [CK_evento_payload_json] CHECK (ISJSON([payload_json]) = 1)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[fecho_caixa] (
        [id] int NOT NULL IDENTITY,
        [id_funcionario] int NOT NULL,
        [rowversion] rowversion NOT NULL,
        [data] date NOT NULL,
        [turno] nvarchar(30) NOT NULL,
        [total_numerario] decimal(18,2) NOT NULL,
        [total_tpa] decimal(18,2) NOT NULL,
        [total_transferencia] decimal(18,2) NOT NULL,
        [total_declarado] decimal(18,2) NOT NULL,
        [diferenca] decimal(18,2) NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_fecho_caixa] PRIMARY KEY ([id]),
        CONSTRAINT [CK_fecho_caixa_totais] CHECK ([total_numerario] >= 0 AND [total_tpa] >= 0 AND [total_transferencia] >= 0 AND [total_declarado] >= 0),
        CONSTRAINT [FK_fecho_caixa_funcionario_id_funcionario] FOREIGN KEY ([id_funcionario]) REFERENCES [rh].[funcionario] ([id_funcionario])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[fecho_dia] (
        [id] int NOT NULL IDENTITY,
        [data] date NOT NULL,
        [executado_em] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [id_utilizador] int NULL,
        CONSTRAINT [PK_fecho_dia] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[indicador_diario] (
        [id] int NOT NULL IDENTITY,
        [data] date NOT NULL,
        [quartos_ocupados] int NOT NULL,
        [total_quartos] int NOT NULL,
        [taxa_ocupacao] int NOT NULL,
        [receita_alojamento] decimal(18,2) NOT NULL,
        [adr] decimal(18,2) NOT NULL,
        [revpar] decimal(18,2) NOT NULL,
        [chegadas] int NOT NULL,
        [partidas] int NOT NULL,
        [no_shows] int NOT NULL,
        [cancelamentos] int NOT NULL,
        CONSTRAINT [PK_indicador_diario] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[log_auditoria] (
        [id] int NOT NULL IDENTITY,
        [id_utilizador] int NULL,
        [accao] nvarchar(80) NOT NULL,
        [entidade] nvarchar(60) NOT NULL,
        [id_entidade] int NULL,
        [antes_json] nvarchar(max) NULL,
        [depois_json] nvarchar(max) NULL,
        [data_hora] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ip] nvarchar(64) NULL,
        CONSTRAINT [PK_log_auditoria] PRIMARY KEY ([id]),
        CONSTRAINT [CK_log_antes_json] CHECK ([antes_json] IS NULL OR ISJSON([antes_json]) = 1),
        CONSTRAINT [CK_log_depois_json] CHECK ([depois_json] IS NULL OR ISJSON([depois_json]) = 1)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [publico].[mensagem_contacto] (
        [id] int NOT NULL IDENTITY,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [assunto] nvarchar(200) NOT NULL,
        [mensagem] nvarchar(max) NOT NULL,
        [data] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [lida] bit NOT NULL,
        CONSTRAINT [PK_mensagem_contacto] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [publico].[newsletter_subscricao] (
        [id] int NOT NULL IDENTITY,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [consentimento] bit NOT NULL,
        [data] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_newsletter_subscricao] PRIMARY KEY ([id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[tipo_quarto] (
        [id_tipo] int NOT NULL IDENTITY,
        [designacao] nvarchar(100) NOT NULL,
        [descricao] nvarchar(max) NOT NULL,
        [capacidade] int NOT NULL,
        [comodidades] nvarchar(max) NOT NULL,
        [imagem] nvarchar(255) NOT NULL,
        [activo] bit NOT NULL,
        CONSTRAINT [PK_tipo_quarto] PRIMARY KEY ([id_tipo]),
        CONSTRAINT [CK_tipo_quarto_capacidade] CHECK ([capacidade] >= 1)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[restricao_cliente] (
        [id] int NOT NULL IDENTITY,
        [id_cliente] int NOT NULL,
        [motivo] nvarchar(max) NOT NULL,
        [data] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [activo] bit NOT NULL,
        CONSTRAINT [PK_restricao_cliente] PRIMARY KEY ([id]),
        CONSTRAINT [FK_restricao_cliente_cliente_id_cliente] FOREIGN KEY ([id_cliente]) REFERENCES [reservas].[cliente] ([id_cliente])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[quarto] (
        [id_quarto] int NOT NULL IDENTITY,
        [numero] nvarchar(20) NOT NULL,
        [andar] int NOT NULL,
        [id_tipo] int NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        [bloqueado_ate] date NULL,
        [motivo_bloqueio] nvarchar(max) NULL,
        [activo] bit NOT NULL,
        [rowversion] rowversion NOT NULL,
        CONSTRAINT [PK_quarto] PRIMARY KEY ([id_quarto]),
        CONSTRAINT [CK_quarto_estado] CHECK ([estado] IN ('livre', 'ocupado', 'por_limpar', 'manutencao')),
        CONSTRAINT [FK_quarto_tipo_quarto_id_tipo] FOREIGN KEY ([id_tipo]) REFERENCES [reservas].[tipo_quarto] ([id_tipo])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[tarifa] (
        [id_tarifa] int NOT NULL IDENTITY,
        [id_tipo] int NOT NULL,
        [preco_noite] decimal(18,2) NOT NULL,
        [data_inicio] date NOT NULL,
        [data_fim] date NOT NULL,
        [epoca] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_tarifa] PRIMARY KEY ([id_tarifa]),
        CONSTRAINT [CK_tarifa_datas] CHECK ([data_fim] >= [data_inicio]),
        CONSTRAINT [CK_tarifa_epoca] CHECK ([epoca] IN ('baixa', 'alta')),
        CONSTRAINT [CK_tarifa_preco] CHECK ([preco_noite] >= 0),
        CONSTRAINT [FK_tarifa_tipo_quarto_id_tipo] FOREIGN KEY ([id_tipo]) REFERENCES [reservas].[tipo_quarto] ([id_tipo])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[reserva] (
        [id_reserva] int NOT NULL IDENTITY,
        [codigo] nvarchar(20) NOT NULL,
        [id_cliente] int NOT NULL,
        [id_quarto] int NOT NULL,
        [data_entrada] date NOT NULL,
        [data_saida] date NOT NULL,
        [n_hospedes] int NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        [valor_total] decimal(18,2) NOT NULL,
        [data_criacao] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [id_funcionario] int NULL,
        [origem] nvarchar(20) NOT NULL,
        [pedidos_especiais] nvarchar(300) NULL,
        [desconto_percentagem] int NOT NULL,
        [desconto_motivo] nvarchar(255) NULL,
        [motivo_desconto] nvarchar(max) NULL,
        [desconto_aprovado] bit NOT NULL,
        [motivo_cancelamento] nvarchar(max) NULL,
        [data_cancelamento] datetime2(0) NULL,
        [expira_em] datetime2(0) NULL,
        [detalhe_noites_json] nvarchar(max) NULL,
        [rotulo_versao] int NOT NULL,
        [idioma] nvarchar(5) NOT NULL,
        [n_adultos] int NOT NULL,
        [n_criancas] int NOT NULL,
        [hora_chegada_prevista] time NULL,
        [preferencias_json] nvarchar(max) NULL,
        [transfer_aeroporto] bit NOT NULL,
        [voo_numero] nvarchar(40) NULL,
        [voo_hora_chegada] datetime2(0) NULL,
        [aceite_politica] bit NOT NULL,
        [aceite_dados] bit NOT NULL,
        [metodo_sinal] nvarchar(20) NULL,
        [observacoes_internas] nvarchar(1000) NULL,
        [idempotency_key] nvarchar(80) NULL,
        [rowversion] rowversion NOT NULL,
        CONSTRAINT [PK_reserva] PRIMARY KEY ([id_reserva]),
        CONSTRAINT [CK_reserva_adultos] CHECK ([n_adultos] >= 1),
        CONSTRAINT [CK_reserva_criancas] CHECK ([n_criancas] >= 0),
        CONSTRAINT [CK_reserva_datas] CHECK ([data_saida] > [data_entrada]),
        CONSTRAINT [CK_reserva_estado] CHECK ([estado] IN ('pendente', 'confirmada', 'cancelada', 'em_curso', 'concluida', 'no_show')),
        CONSTRAINT [CK_reserva_noites_json] CHECK ([detalhe_noites_json] IS NULL OR ISJSON([detalhe_noites_json]) = 1),
        CONSTRAINT [CK_reserva_origem] CHECK ([origem] IN ('site', 'recepcao', 'telefone', 'empresa')),
        CONSTRAINT [CK_reserva_pref_json] CHECK ([preferencias_json] IS NULL OR ISJSON([preferencias_json]) = 1),
        CONSTRAINT [CK_reserva_valor] CHECK ([valor_total] >= 0),
        CONSTRAINT [FK_reserva_cliente_id_cliente] FOREIGN KEY ([id_cliente]) REFERENCES [reservas].[cliente] ([id_cliente]),
        CONSTRAINT [FK_reserva_funcionario_id_funcionario] FOREIGN KEY ([id_funcionario]) REFERENCES [rh].[funcionario] ([id_funcionario]),
        CONSTRAINT [FK_reserva_quarto_id_quarto] FOREIGN KEY ([id_quarto]) REFERENCES [reservas].[quarto] ([id_quarto])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[hospedagem] (
        [id_hospedagem] int NOT NULL IDENTITY,
        [id_reserva] int NULL,
        [id_cliente] int NOT NULL,
        [id_quarto] int NOT NULL,
        [data_checkin] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [data_checkout] datetime2(0) NULL,
        [estado] nvarchar(20) NOT NULL,
        [id_funcionario] int NOT NULL,
        [hora_prevista_saida] nvarchar(10) NULL,
        [observacoes] nvarchar(1000) NULL,
        [caucao_valor] decimal(18,2) NOT NULL,
        [caucao_metodo] nvarchar(20) NULL,
        [taxa_checkin_antecipado] decimal(18,2) NOT NULL,
        [taxa_checkout_tardio] decimal(18,2) NOT NULL,
        [conta_em_aberto] bit NOT NULL,
        [motivo_conta_aberta] nvarchar(500) NULL,
        [rowversion] rowversion NOT NULL,
        CONSTRAINT [PK_hospedagem] PRIMARY KEY ([id_hospedagem]),
        CONSTRAINT [CK_hospedagem_caucao] CHECK ([caucao_valor] >= 0),
        CONSTRAINT [CK_hospedagem_estado] CHECK ([estado] IN ('activa', 'encerrada')),
        CONSTRAINT [CK_hospedagem_taxas] CHECK ([taxa_checkin_antecipado] >= 0 AND [taxa_checkout_tardio] >= 0),
        CONSTRAINT [FK_hospedagem_cliente_id_cliente] FOREIGN KEY ([id_cliente]) REFERENCES [reservas].[cliente] ([id_cliente]),
        CONSTRAINT [FK_hospedagem_funcionario_id_funcionario] FOREIGN KEY ([id_funcionario]) REFERENCES [rh].[funcionario] ([id_funcionario]),
        CONSTRAINT [FK_hospedagem_quarto_id_quarto] FOREIGN KEY ([id_quarto]) REFERENCES [reservas].[quarto] ([id_quarto]),
        CONSTRAINT [FK_hospedagem_reserva_id_reserva] FOREIGN KEY ([id_reserva]) REFERENCES [reservas].[reserva] ([id_reserva])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[reserva_crianca] (
        [id_reserva_crianca] int NOT NULL IDENTITY,
        [id_reserva] int NOT NULL,
        [idade] int NOT NULL,
        CONSTRAINT [PK_reserva_crianca] PRIMARY KEY ([id_reserva_crianca]),
        CONSTRAINT [CK_reserva_crianca_idade] CHECK ([idade] >= 0 AND [idade] <= 17),
        CONSTRAINT [FK_reserva_crianca_reserva_id_reserva] FOREIGN KEY ([id_reserva]) REFERENCES [reservas].[reserva] ([id_reserva])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[hospede_acompanhante] (
        [id] int NOT NULL IDENTITY,
        [id_hospedagem] int NOT NULL,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [bi_passaporte] nvarchar(60) NULL,
        [data_nascimento] date NULL,
        [parentesco] nvarchar(60) NULL,
        CONSTRAINT [PK_hospede_acompanhante] PRIMARY KEY ([id]),
        CONSTRAINT [FK_hospede_acompanhante_hospedagem_id_hospedagem] FOREIGN KEY ([id_hospedagem]) REFERENCES [reservas].[hospedagem] ([id_hospedagem])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE TABLE [reservas].[pagamento] (
        [id_pagamento] int NOT NULL IDENTITY,
        [id_reserva] int NULL,
        [id_hospedagem] int NULL,
        [valor] decimal(18,2) NOT NULL,
        [metodo] nvarchar(20) NOT NULL,
        [tipo] nvarchar(20) NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        [numero_comprovativo] nvarchar(30) NULL,
        [motivo_estorno] nvarchar(max) NULL,
        [data_pagamento] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [id_funcionario] int NOT NULL,
        [rowversion] rowversion NOT NULL,
        CONSTRAINT [PK_pagamento] PRIMARY KEY ([id_pagamento]),
        CONSTRAINT [CK_pagamento_estado] CHECK ([estado] IN ('confirmado', 'validado', 'por_validar', 'estornado')),
        CONSTRAINT [CK_pagamento_metodo] CHECK ([metodo] IN ('numerario', 'tpa', 'transferencia')),
        CONSTRAINT [CK_pagamento_tipo] CHECK ([tipo] IN ('sinal', 'final', 'reembolso', 'penalizacao')),
        CONSTRAINT [CK_pagamento_valor] CHECK ([valor] >= 0),
        CONSTRAINT [FK_pagamento_funcionario_id_funcionario] FOREIGN KEY ([id_funcionario]) REFERENCES [rh].[funcionario] ([id_funcionario]),
        CONSTRAINT [FK_pagamento_hospedagem_id_hospedagem] FOREIGN KEY ([id_hospedagem]) REFERENCES [reservas].[hospedagem] ([id_hospedagem]),
        CONSTRAINT [FK_pagamento_reserva_id_reserva] FOREIGN KEY ([id_reserva]) REFERENCES [reservas].[reserva] ([id_reserva])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_cliente_bi_passaporte] ON [reservas].[cliente] ([bi_passaporte]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_evento_integracao_processado] ON [reservas].[evento_integracao] ([processado]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_evento_integracao_tipo] ON [reservas].[evento_integracao] ([tipo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_fecho_caixa_id_funcionario] ON [reservas].[fecho_caixa] ([id_funcionario]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_fecho_dia_data] ON [reservas].[fecho_dia] ([data]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [ix_hospedagem_estado] ON [reservas].[hospedagem] ([estado]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_hospedagem_id_cliente] ON [reservas].[hospedagem] ([id_cliente]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_hospedagem_id_funcionario] ON [reservas].[hospedagem] ([id_funcionario]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_hospedagem_id_reserva] ON [reservas].[hospedagem] ([id_reserva]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UQ_hospedagem_quarto_activo] ON [reservas].[hospedagem] ([id_quarto]) WHERE [estado] = ''activa''');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_hospede_acompanhante_id_hospedagem] ON [reservas].[hospede_acompanhante] ([id_hospedagem]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_indicador_diario_data] ON [reservas].[indicador_diario] ([data]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_newsletter_subscricao_email] ON [publico].[newsletter_subscricao] ([email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_pagamento_id_funcionario] ON [reservas].[pagamento] ([id_funcionario]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_pagamento_id_hospedagem] ON [reservas].[pagamento] ([id_hospedagem]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_pagamento_id_reserva] ON [reservas].[pagamento] ([id_reserva]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_pagamento_numero_comprovativo] ON [reservas].[pagamento] ([numero_comprovativo]) WHERE [numero_comprovativo] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [ix_quarto_estado] ON [reservas].[quarto] ([estado]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_quarto_id_tipo] ON [reservas].[quarto] ([id_tipo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_quarto_numero] ON [reservas].[quarto] ([numero]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [ix_reserva_cliente] ON [reservas].[reserva] ([id_cliente]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_reserva_codigo] ON [reservas].[reserva] ([codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [ix_reserva_entrada] ON [reservas].[reserva] ([data_entrada]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [ix_reserva_estado] ON [reservas].[reserva] ([estado]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_reserva_id_funcionario] ON [reservas].[reserva] ([id_funcionario]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_reserva_idempotency_key] ON [reservas].[reserva] ([idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [ix_reserva_quarto_datas] ON [reservas].[reserva] ([id_quarto], [data_entrada], [data_saida]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_reserva_crianca_id_reserva] ON [reservas].[reserva_crianca] ([id_reserva]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_restricao_cliente_id_cliente] ON [reservas].[restricao_cliente] ([id_cliente]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE INDEX [IX_tarifa_id_tipo] ON [reservas].[tarifa] ([id_tipo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tipo_quarto_designacao] ON [reservas].[tipo_quarto] ([designacao]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220030813_InitialReservas'
)
BEGIN
    INSERT INTO [reservas].[__EFMigrationsHistory_Reservas] ([MigrationId], [ProductVersion])
    VALUES (N'20261220030813_InitialReservas', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [acesso_lounge_executivo] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [area_m2] decimal(5,1) NOT NULL DEFAULT 0.0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [camas_json] nvarchar(max) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [camas_sofa] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [entrada_privativa] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [galeria_json] nvarchar(max) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [jacuzzi] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [kitchenette] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [max_hospedes] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [n_casas_banho] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [n_quartos_dormir] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [sala_estar] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [sala_jantar] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [varanda] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    ALTER TABLE [reservas].[tipo_quarto] ADD [vista] nvarchar(30) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    CREATE TABLE [reservas].[comodidade] (
        [id_comodidade] int NOT NULL IDENTITY,
        [codigo] nvarchar(60) NOT NULL,
        [nome_pt] nvarchar(120) NOT NULL,
        [nome_en] nvarchar(120) NOT NULL,
        [categoria] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_comodidade] PRIMARY KEY ([id_comodidade]),
        CONSTRAINT [CK_comodidade_categoria] CHECK ([categoria] IN ('conforto', 'cozinha', 'tecnologia', 'vista', 'acesso'))
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    CREATE TABLE [reservas].[tipo_quarto_comodidade] (
        [id_tipo] int NOT NULL,
        [id_comodidade] int NOT NULL,
        CONSTRAINT [PK_tipo_quarto_comodidade] PRIMARY KEY ([id_tipo], [id_comodidade]),
        CONSTRAINT [FK_tipo_quarto_comodidade_comodidade_id_comodidade] FOREIGN KEY ([id_comodidade]) REFERENCES [reservas].[comodidade] ([id_comodidade]),
        CONSTRAINT [FK_tipo_quarto_comodidade_tipo_quarto_id_tipo] FOREIGN KEY ([id_tipo]) REFERENCES [reservas].[tipo_quarto] ([id_tipo])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    EXEC(N'ALTER TABLE [reservas].[tipo_quarto] ADD CONSTRAINT [CK_tipo_quarto_area] CHECK ([area_m2] > 0)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    EXEC(N'ALTER TABLE [reservas].[tipo_quarto] ADD CONSTRAINT [CK_tipo_quarto_camas_json] CHECK (ISJSON([camas_json]) = 1)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    EXEC(N'ALTER TABLE [reservas].[tipo_quarto] ADD CONSTRAINT [CK_tipo_quarto_casas_banho] CHECK ([n_casas_banho] >= 1)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    EXEC(N'ALTER TABLE [reservas].[tipo_quarto] ADD CONSTRAINT [CK_tipo_quarto_galeria_json] CHECK (ISJSON([galeria_json]) = 1)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    EXEC(N'ALTER TABLE [reservas].[tipo_quarto] ADD CONSTRAINT [CK_tipo_quarto_max_hospedes] CHECK ([max_hospedes] >= [capacidade])');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    EXEC(N'ALTER TABLE [reservas].[tipo_quarto] ADD CONSTRAINT [CK_tipo_quarto_quartos_dormir] CHECK ([n_quartos_dormir] >= 1)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    CREATE UNIQUE INDEX [IX_comodidade_codigo] ON [reservas].[comodidade] ([codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    CREATE INDEX [IX_tipo_quarto_comodidade_id_comodidade] ON [reservas].[tipo_quarto_comodidade] ([id_comodidade]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220074548_AddRoomTypeSpecsAndAmenities'
)
BEGIN
    INSERT INTO [reservas].[__EFMigrationsHistory_Reservas] ([MigrationId], [ProductVersion])
    VALUES (N'20261220074548_AddRoomTypeSpecsAndAmenities', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    ALTER TABLE [reservas].[contador_codigo] DROP CONSTRAINT [PK_contador_codigo];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    ALTER TABLE [reservas].[contador_codigo] ADD [prefixo] nvarchar(10) NOT NULL DEFAULT N'';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    ALTER TABLE [reservas].[contador_codigo] ADD CONSTRAINT [PK_contador_codigo] PRIMARY KEY ([prefixo], [ano]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[boutique_marcacao] (
        [id_marcacao] int NOT NULL IDENTITY,
        [codigo] nvarchar(20) NOT NULL,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [telefone] nvarchar(30) NOT NULL,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [data_hora] datetime2(0) NOT NULL,
        [n_pessoas] int NOT NULL,
        [tipo] nvarchar(20) NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        [observacoes_internas] nvarchar(1000) NULL,
        [idempotency_key] nvarchar(80) NULL,
        [data_criacao] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_boutique_marcacao] PRIMARY KEY ([id_marcacao]),
        CONSTRAINT [CK_boutique_estado] CHECK ([estado] IN ('nova', 'confirmada', 'realizada', 'cancelada', 'nao_compareceu')),
        CONSTRAINT [CK_boutique_pessoas] CHECK ([n_pessoas] >= 1 AND [n_pessoas] <= 10),
        CONSTRAINT [CK_boutique_tipo] CHECK ([tipo] IN ('visita', 'degustacao'))
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[evento_sala] (
        [id_sala] int NOT NULL IDENTITY,
        [nome] nvarchar(100) NOT NULL,
        [area_m2] decimal(6,1) NOT NULL,
        [descricao_pt] nvarchar(500) NOT NULL,
        [descricao_en] nvarchar(500) NOT NULL,
        [imagem] nvarchar(255) NOT NULL,
        [activo] bit NOT NULL,
        CONSTRAINT [PK_evento_sala] PRIMARY KEY ([id_sala])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[jool_encomenda] (
        [id_encomenda] int NOT NULL IDENTITY,
        [codigo] nvarchar(20) NOT NULL,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [telefone] nvarchar(30) NOT NULL,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [tipo_entrega] nvarchar(20) NOT NULL,
        [morada] nvarchar(300) NULL,
        [data_pretendida] date NOT NULL,
        [mensagem_cartao] nvarchar(300) NULL,
        [estado] nvarchar(20) NOT NULL,
        [total] decimal(18,2) NOT NULL,
        [observacoes_internas] nvarchar(1000) NULL,
        [idempotency_key] nvarchar(80) NULL,
        [data_criacao] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_jool_encomenda] PRIMARY KEY ([id_encomenda]),
        CONSTRAINT [CK_jool_encomenda_entrega] CHECK ([tipo_entrega] IN ('levantamento', 'entrega')),
        CONSTRAINT [CK_jool_encomenda_estado] CHECK ([estado] IN ('nova', 'confirmada', 'em_preparacao', 'pronta', 'entregue', 'cancelada')),
        CONSTRAINT [CK_jool_encomenda_total] CHECK ([total] >= 0)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[jool_produto] (
        [id_produto] int NOT NULL IDENTITY,
        [categoria] nvarchar(20) NOT NULL,
        [nome_pt] nvarchar(150) NOT NULL,
        [nome_en] nvarchar(150) NOT NULL,
        [descricao_pt] nvarchar(500) NOT NULL,
        [descricao_en] nvarchar(500) NOT NULL,
        [n_pecas] int NOT NULL,
        [preco] decimal(18,2) NOT NULL,
        [imagem] nvarchar(255) NOT NULL,
        [activo] bit NOT NULL,
        [disponivel_ate] date NULL,
        CONSTRAINT [PK_jool_produto] PRIMARY KEY ([id_produto]),
        CONSTRAINT [CK_jool_produto_cat] CHECK ([categoria] IN ('caixa', 'colecao_oferta', 'sazonal')),
        CONSTRAINT [CK_jool_produto_pecas] CHECK ([n_pecas] >= 1),
        CONSTRAINT [CK_jool_produto_preco] CHECK ([preco] >= 0)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[viagem_pedido] (
        [id_pedido] int NOT NULL IDENTITY,
        [codigo] nvarchar(20) NOT NULL,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [telefone] nvarchar(30) NOT NULL,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [servicos_json] nvarchar(max) NOT NULL,
        [destino] nvarchar(200) NOT NULL,
        [data_partida] date NULL,
        [data_regresso] date NULL,
        [n_viajantes] int NOT NULL,
        [orcamento_aproximado] nvarchar(100) NULL,
        [mensagem] nvarchar(1000) NULL,
        [consentimento] bit NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        [notas_internas] nvarchar(1000) NULL,
        [idempotency_key] nvarchar(80) NULL,
        [data_criacao] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_viagem_pedido] PRIMARY KEY ([id_pedido]),
        CONSTRAINT [CK_viagem_estado] CHECK ([estado] IN ('novo', 'em_contacto', 'proposta_enviada', 'fechado', 'cancelado')),
        CONSTRAINT [CK_viagem_servicos] CHECK (ISJSON([servicos_json]) = 1),
        CONSTRAINT [CK_viagem_viajantes] CHECK ([n_viajantes] >= 1)
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[evento_pedido] (
        [id_pedido] int NOT NULL IDENTITY,
        [codigo] nvarchar(20) NOT NULL,
        [nome] nvarchar(150) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [empresa] nvarchar(150) NULL,
        [telefone] nvarchar(30) NOT NULL,
        [email] nvarchar(200) COLLATE Latin1_General_100_CI_AI NOT NULL,
        [tipo_evento] nvarchar(30) NOT NULL,
        [id_sala] int NULL,
        [data_evento] date NOT NULL,
        [hora_inicio] time NOT NULL,
        [hora_fim] time NOT NULL,
        [n_pessoas] int NOT NULL,
        [servicos_json] nvarchar(max) NOT NULL,
        [mensagem] nvarchar(1000) NULL,
        [consentimento] bit NOT NULL,
        [estado] nvarchar(20) NOT NULL,
        [notas_internas] nvarchar(1000) NULL,
        [idempotency_key] nvarchar(80) NULL,
        [data_criacao] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_evento_pedido] PRIMARY KEY ([id_pedido]),
        CONSTRAINT [CK_evento_estado] CHECK ([estado] IN ('novo', 'em_analise', 'proposta_enviada', 'confirmado', 'cancelado')),
        CONSTRAINT [CK_evento_pessoas] CHECK ([n_pessoas] >= 1),
        CONSTRAINT [CK_evento_servicos] CHECK (ISJSON([servicos_json]) = 1),
        CONSTRAINT [FK_evento_pedido_evento_sala_id_sala] FOREIGN KEY ([id_sala]) REFERENCES [publico].[evento_sala] ([id_sala])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[evento_sala_capacidade] (
        [id] int NOT NULL IDENTITY,
        [id_sala] int NOT NULL,
        [formato] nvarchar(20) NOT NULL,
        [capacidade] int NOT NULL,
        CONSTRAINT [PK_evento_sala_capacidade] PRIMARY KEY ([id]),
        CONSTRAINT [CK_evento_cap_formato] CHECK ([formato] IN ('teatro', 'escola', 'em_u', 'banquete', 'cocktail')),
        CONSTRAINT [CK_evento_cap_val] CHECK ([capacidade] >= 1),
        CONSTRAINT [FK_evento_sala_capacidade_evento_sala_id_sala] FOREIGN KEY ([id_sala]) REFERENCES [publico].[evento_sala] ([id_sala])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE TABLE [publico].[jool_encomenda_item] (
        [id] int NOT NULL IDENTITY,
        [id_encomenda] int NOT NULL,
        [id_produto] int NOT NULL,
        [quantidade] int NOT NULL,
        [preco_unitario] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_jool_encomenda_item] PRIMARY KEY ([id]),
        CONSTRAINT [CK_jool_item_preco] CHECK ([preco_unitario] >= 0),
        CONSTRAINT [CK_jool_item_qtd] CHECK ([quantidade] >= 1),
        CONSTRAINT [FK_jool_encomenda_item_jool_encomenda_id_encomenda] FOREIGN KEY ([id_encomenda]) REFERENCES [publico].[jool_encomenda] ([id_encomenda]),
        CONSTRAINT [FK_jool_encomenda_item_jool_produto_id_produto] FOREIGN KEY ([id_produto]) REFERENCES [publico].[jool_produto] ([id_produto])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE UNIQUE INDEX [IX_boutique_marcacao_codigo] ON [publico].[boutique_marcacao] ([codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_boutique_marcacao_idempotency_key] ON [publico].[boutique_marcacao] ([idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE UNIQUE INDEX [IX_evento_pedido_codigo] ON [publico].[evento_pedido] ([codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE INDEX [IX_evento_pedido_id_sala] ON [publico].[evento_pedido] ([id_sala]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_evento_pedido_idempotency_key] ON [publico].[evento_pedido] ([idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE UNIQUE INDEX [IX_evento_sala_nome] ON [publico].[evento_sala] ([nome]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE INDEX [IX_evento_sala_capacidade_id_sala] ON [publico].[evento_sala_capacidade] ([id_sala]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE UNIQUE INDEX [IX_jool_encomenda_codigo] ON [publico].[jool_encomenda] ([codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_jool_encomenda_idempotency_key] ON [publico].[jool_encomenda] ([idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE INDEX [IX_jool_encomenda_item_id_encomenda] ON [publico].[jool_encomenda_item] ([id_encomenda]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE INDEX [IX_jool_encomenda_item_id_produto] ON [publico].[jool_encomenda_item] ([id_produto]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    CREATE UNIQUE INDEX [IX_viagem_pedido_codigo] ON [publico].[viagem_pedido] ([codigo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_viagem_pedido_idempotency_key] ON [publico].[viagem_pedido] ([idempotency_key]) WHERE [idempotency_key] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220152058_AddJoolTravelEventsAndInbox'
)
BEGIN
    INSERT INTO [reservas].[__EFMigrationsHistory_Reservas] ([MigrationId], [ProductVersion])
    VALUES (N'20261220152058_AddJoolTravelEventsAndInbox', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220184244_AddTipoQuartoFotos'
)
BEGIN
    CREATE TABLE [reservas].[tipo_quarto_foto] (
        [id_foto] int NOT NULL IDENTITY,
        [id_tipo] int NOT NULL,
        [caminho] nvarchar(300) NOT NULL,
        [legenda_pt] nvarchar(200) NOT NULL,
        [legenda_en] nvarchar(200) NOT NULL,
        [categoria] nvarchar(20) NOT NULL,
        [ordem] int NOT NULL,
        [principal] bit NOT NULL,
        [hash_conteudo] char(64) NOT NULL,
        CONSTRAINT [PK_tipo_quarto_foto] PRIMARY KEY ([id_foto]),
        CONSTRAINT [CK_tipo_quarto_foto_cat] CHECK ([categoria] IN ('quarto', 'casa_de_banho', 'sala', 'varanda', 'vista', 'outra')),
        CONSTRAINT [FK_tipo_quarto_foto_tipo_quarto_id_tipo] FOREIGN KEY ([id_tipo]) REFERENCES [reservas].[tipo_quarto] ([id_tipo])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220184244_AddTipoQuartoFotos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tipo_quarto_foto_id_tipo_caminho] ON [reservas].[tipo_quarto_foto] ([id_tipo], [caminho]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220184244_AddTipoQuartoFotos'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tipo_quarto_foto_id_tipo_hash_conteudo] ON [reservas].[tipo_quarto_foto] ([id_tipo], [hash_conteudo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [reservas].[__EFMigrationsHistory_Reservas]
    WHERE [MigrationId] = N'20261220184244_AddTipoQuartoFotos'
)
BEGIN
    INSERT INTO [reservas].[__EFMigrationsHistory_Reservas] ([MigrationId], [ProductVersion])
    VALUES (N'20261220184244_AddTipoQuartoFotos', N'8.0.11');
END;
GO

COMMIT;
GO

