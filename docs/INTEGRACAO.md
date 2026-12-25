# Contrato de Integração — Sistema HotelGest (C# / .NET 10 + SQL Server)

Este documento define o contrato técnico para integrar os 4 módulos do Sistema HotelGest (**Palmeiras Suite Hotel**) numa única solução .NET 10 com base de dados **Microsoft SQL Server** partilhada (`HotelGest`).

---

## 1. Estrutura da Solução, Schemas e Prefixos de API

```text
hotelgest/
  docker-compose.yml
  .env.example
  database/
    scripts/
      00_security_and_backup.sql -> Utilizador hotelgest_app, permissões e backup/restauro
      01_auth.sql                -> Script SQL idempotente (auth + rh.funcionario)
      02_reservas.sql            -> Script SQL idempotente (reservas + publico)
    seed/
      seed_reservas.sql          -> Seed T-SQL idempotente
  backend/
    HotelGest.sln
    src/
      HotelGest.Api/             -> Host ASP.NET Core, Program.cs, middlewares, DbSeeder
      HotelGest.Core/            -> DbSchemas, contratos, eventos, excepções
      HotelGest.Auth/            -> Autenticação partilhada (schema auth + stub rh.funcionario)
      HotelGest.Reservas/        -> Módulo 1 (schema reservas + tabelas publico)
      HotelGest.Public/          -> Site público (/api/public/*)
      HotelGest.Restaurante/     -> Módulo 2 (schema restaurante)
      HotelGest.Housekeeping/    -> Módulo 3 (schema housekeeping)
      HotelGest.RhFinanceiro/    -> Módulo 4 (schema rh)
    tests/
      HotelGest.Reservas.Tests/  -> Testes xUnit + Testcontainers.MsSql (SQL Server 2022)
```

| Módulo | Prefixo HTTP | Schema SQL Server | Histórico EF Core |
|---|---|---|---|
| Autenticação Comum | `/api/auth` | `auth` (+ stub `rh.funcionario`) | `auth.__EFMigrationsHistory_Auth` |
| Site Público | `/api/public` | `publico` | *(gerido no ReservasDbContext)* |
| M1 — Reservas e Recepção | `/api/reservas` | `reservas` | `reservas.__EFMigrationsHistory_Reservas` |
| M2 — Restaurante e Serviços | `/api/restaurante` | `restaurante` | `restaurante.__EFMigrationsHistory_Restaurante` |
| M3 — Housekeeping e Manutenção | `/api/housekeeping` | `housekeeping` | `housekeeping.__EFMigrationsHistory_Housekeeping` |
| M4 — RH e Financeiro | `/api/rh-financeiro` | `rh` | `rh.__EFMigrationsHistory_Rh` |

> Os nomes dos schemas estão centralizados em [DbSchemas.cs](file:///c:/hotelgest/backend/src/HotelGest.Core/Data/DbSchemas.cs) (podem ser alterados para `dbo` num único local se o grupo preferir).

---

## 2. Ordem de Aplicação das Migrações (Obrigatória)

1. `Auth` (`AuthDbContext` — cria os schemas `auth` e `rh`, incluindo o stub `rh.funcionario`)
2. `rh` (quando o M4 substituir o stub `rh.funcionario`)
3. `Reservas` (`ReservasDbContext` — cria o schema `reservas` e `publico`, referenciando `rh.funcionario` com `ExcludeFromMigrations()`)
4. `Public` (endpoints sobre as tabelas do schema `publico`)
5. Módulos restantes (`Restaurante`, `Housekeeping`, `RhFinanceiro`)

Os scripts idempotentes equivalentes estão em `database/scripts/` para execução directa no SSMS ou Azure Data Studio.

---

## 3. Convenções Partilhadas (SQL Server)

1. **Base de dados única**: `HotelGest` (`ConnectionStrings:Default`, com `EnableRetryOnFailure` activo e `CreateExecutionStrategy()` em transacções manuais).
2. **Tipos de dados**:
   - Chaves primárias: `int IDENTITY(1,1)` com nome `id_<tabela>`.
   - Valores monetários: `decimal(18,2)` com `CHECK (>= 0)` (nunca `float`/`double`).
   - Datas e horas: `DateOnly -> date`, `TimeOnly -> time`, `DateTime -> datetime2(0)` em UTC (`SYSUTCDATETIME()` por omissão; fuso de apresentação `Africa/Luanda`, UTC+1).
   - Booleanos: `bit`.
   - Texto pesquisável (`nome`, `email`, `username`): collation `Latin1_General_100_CI_AI`.
   - Estados/enums: `nvarchar(20)` em minúsculas com `CHECK (...)`.
   - Campos JSON: `nvarchar(max)` com `CHECK (ISJSON(col) = 1)`.
   - Concorrência optimista: coluna `rowversion` (`[Timestamp]`) em `reserva`, `quarto`, `hospedagem` e `pagamento`.
   - Chaves estrangeiras: `ON DELETE NO ACTION`.
3. **Referências entre módulos**: mapear entidades de outros módulos com `ToTable("tabela", "schema", t => t.ExcludeFromMigrations())` para o EF criar a FK sem tentar recriar a tabela.

---

## 4. Segurança e Concorrência

- **Utilizador de aplicação**: a API deve ligar-se com `hotelgest_app` (`db_datareader`, `db_datawriter`, `EXECUTE` nos schemas), nunca com `sa` em produção. Ver [00_security_and_backup.sql](file:///c:/hotelgest/database/scripts/00_security_and_backup.sql).
- **Sobreposição e códigos**: reservas usam `IsolationLevel.Serializable` com repetição automática em deadlock (`SqlException 1205`) e código sequencial via `UPDATE ... OUTPUT inserted.ultimo` em `reservas.contador_codigo`.

---

## 5. Contratos de Integração M1

- `GET /api/reservas/integracao/quartos/{id_quarto}`
- `PATCH /api/reservas/integracao/quartos/{id_quarto}/estado` (M3: `por_limpar -> livre`)
- `GET /api/reservas/integracao/hospedagens/activa?quarto={id_quarto}` (M2)
- `GET /api/reservas/integracao/hospedagens/{id_hospedagem}/conta-alojamento` (M4)
- Interface em processo: `IReservasIntegracao` (`HotelGest.Core.Contracts`).
- Adaptador de consumos: `IConsumosAdapter` (`Integracao:M2 = true/false`).
- Outbox: tabela `reservas.evento_integracao` + `IEventBus` (`reserva.confirmada`, `reserva.cancelada`, `hospedagem.checkin`, `hospedagem.checkout`).
