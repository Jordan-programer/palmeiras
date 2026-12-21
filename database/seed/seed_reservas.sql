-- =============================================================================
-- HotelGest - Seed T-SQL Idempotente (Módulo 1: Reservas e Recepção)
-- Executar após 01_auth.sql e 02_reservas.sql.
-- =============================================================================
USE [HotelGest];
GO

SET NOCOUNT ON;

-- 1. Configurações por omissão
MERGE [reservas].[configuracao_hotel] AS target
USING (VALUES
    (N'hora_checkin', N'14:00', N'Hora padrão de check-in', N'time'),
    (N'hora_checkout', N'12:00', N'Hora padrão de check-out', N'time'),
    (N'checkin_antecipado_taxa', N'50', N'Taxa (%) da diária para check-in antecipado (10:00–14:00)', N'int'),
    (N'checkin_antecipado_antes_10_taxa', N'100', N'Taxa (%) da diária para check-in antes das 10:00', N'int'),
    (N'checkout_tardio_taxa', N'50', N'Taxa (%) da diária para check-out tardio até às 18:00', N'int'),
    (N'checkout_tardio_apos_18_taxa', N'100', N'Taxa (%) da diária para check-out após as 18:00', N'int'),
    (N'sinal_percentagem', N'30', N'Percentagem (%) do sinal exigido para confirmar reservas online', N'int'),
    (N'pendente_expira_horas', N'24', N'Horas até expirar uma reserva online pendente sem sinal', N'int'),
    (N'cancelamento_gratuito_horas', N'48', N'Horas antes da entrada para cancelamento sem encargos', N'int'),
    (N'cancelamento_tardio_penalizacao', N'1', N'Nº de noites de penalização no cancelamento tardio (<48h)', N'int'),
    (N'no_show_penalizacao', N'100', N'Penalização (%) da 1ª noite em caso de no-show', N'int'),
    (N'no_show_hora_limite', N'18:00', N'Hora limite no dia de entrada antes de marcar no-show', N'time'),
    (N'estadia_minima_noites', N'1', N'Número mínimo de noites por reserva', N'int'),
    (N'estadia_maxima_noites', N'30', N'Número máximo de noites por reserva', N'int'),
    (N'antecedencia_maxima_dias', N'365', N'Antecedência máxima em dias para reservas', N'int'),
    (N'overbooking_permitido', N'false', N'Permitir overbooking (true/false)', N'bool'),
    (N'iva_percentagem', N'14', N'Taxa de IVA (%) aplicável', N'int'),
    (N'taxa_servico_percentagem', N'0', N'Taxa de serviço (%) aplicável', N'int'),
    (N'idade_crianca_gratis', N'5', N'Idade máxima (anos) para estadia gratuita de criança', N'int'),
    (N'idade_crianca_reduzida_ate', N'12', N'Idade máxima (anos) para tarifa reduzida de criança', N'int'),
    (N'desconto_crianca_reduzida', N'50', N'Desconto (%) para criança em tarifa reduzida', N'int'),
    (N'hospede_extra_taxa', N'15000', N'Taxa por noite (Kz) para hóspede/cama extra', N'int'),
    (N'desconto_maximo_recepcionista', N'10', N'Desconto máximo (%) que um recepcionista pode aplicar sem aprovação', N'int')
) AS src ([chave], [valor], [descricao], [tipo])
ON target.[chave] = src.[chave]
WHEN NOT MATCHED THEN
    INSERT ([chave], [valor], [descricao], [tipo])
    VALUES (src.[chave], src.[valor], src.[descricao], src.[tipo]);
GO

-- 2. Tipos de Quarto (se ainda vazio)
IF NOT EXISTS (SELECT 1 FROM [reservas].[tipo_quarto])
BEGIN
    INSERT INTO [reservas].[tipo_quarto] ([designacao], [descricao], [capacidade], [comodidades], [imagem], [activo])
    VALUES
        (N'Junior Suite', N'Cama king-size e cama de solteiro, sala de estar luminosa e vista para o Oceano Atlântico e Talatona.', 3, N'Wi-Fi, Ar condicionado, Smart TV 55", Cofre, Minibar, Varanda', N'/img/junior-suite.jpg', 1),
        (N'Standard Suite King', N'Cama king-size, sala de estar separada e decoração contemporânea com materiais naturais angolanos.', 2, N'Wi-Fi, Ar condicionado, Smart TV 50", Secretária executiva, Cofre, Minibar', N'/img/standard-king.jpg', 1),
        (N'Standard Suite Twin', N'Duas camas twin confortáveis e zona de estar acolhedora com luz natural.', 2, N'Wi-Fi, Ar condicionado, Smart TV 50", Secretária, Cofre, Minibar', N'/img/standard-twin.jpg', 1),
        (N'Deluxe Suite', N'Zonas de estar e de refeições amplas, cama king e camas twin, jacuzzi privativo e varanda panorâmica.', 4, N'Wi-Fi, Jacuzzi privativo, Chuveiro tipo chuva, Varanda panorâmica, Smart TV 65"', N'/img/deluxe-suite.jpg', 1),
        (N'Executive Suite', N'Cama king, cama twin, salas de estar e de refeições separadas e vista ampla sobre Luanda Sul.', 4, N'Wi-Fi, Sala de reuniões privada, Duas casas de banho, Varanda, Smart TV 65"', N'/img/executive-suite.jpg', 1),
        (N'Premium Suite', N'Planta ampla de assinatura com camas king e twin, salas separadas e terraço privativo.', 4, N'Wi-Fi, Terraço privativo, Jacuzzi, Sala de jantar, Smart TV 75"', N'/img/premium-suite.jpg', 1);
END
GO
