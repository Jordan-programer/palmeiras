# HotelGest — Palmeiras Suite Hotel (Módulo 1: Reservas e Recepção)

Sistema de gestão hoteleira **HotelGest** desenvolvido para o caso de estudo **Palmeiras Suite Hotel** (Talatona, Luanda Sul, Angola). Inclui o site público bilingue (**PT | EN**), a autenticação comum partilhada entre os 4 módulos e o **Módulo 1 (Reservas e Recepção)**.

---

## Stack Tecnológica

- **Base de Dados**: Microsoft SQL Server (2022/2025/Express), base de dados única `HotelGest` com schemas por módulo (`auth`, `reservas`, `publico`, `rh`, `restaurante`, `housekeeping`).
- **Backend**: C# 14, .NET 10 (LTS), ASP.NET Core Web API, Entity Framework Core 10 (`Microsoft.EntityFrameworkCore.SqlServer`), FluentValidation, JWT Bearer, QuestPDF, QRCoder, Swagger/OpenAPI.
- **Testes**: xUnit, FluentAssertions, `WebApplicationFactory` com **Testcontainers.MsSql** (SQL Server 2022 real em Docker).
- **Frontend**: TypeScript, React 18 + Vite, React Router, TanStack Query, react-i18next (`pt` / `en` no site público; `pt-AO` na área interna), Tailwind CSS, Zod, `html5-qrcode`.

---

## Como Correr Localmente (SQL Server + .NET 10)

### 1. Arrancar o SQL Server (Docker)

Copiar `.env.example` para `.env` na raiz `hotelgest/` e definir `MSSQL_SA_PASSWORD`:

```bash
cd hotelgest
docker compose up -d
```

*(Alternativa em Windows sem Docker: usar SQL Server Express ou LocalDB e ajustar a connection string em `user-secrets`.)*

### 2. Configurar Segredos e Aplicar Migrações

```bash
cd hotelgest/backend/src/HotelGest.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=HotelGest;User Id=sa;Password=<SUA_PASSWORD>;TrustServerCertificate=True;Encrypt=True"
dotnet ef database update --context AuthDbContext --project ..\HotelGest.Auth
dotnet ef database update --context ReservasDbContext --project ..\HotelGest.Reservas
dotnet run -- seed
dotnet run
```

*(Para o grupo: aplicar as migrações pela ordem `Auth` -> `rh` -> `Reservas` -> `Public` ou executar os scripts SQL idempotentes em `database/scripts/01_auth.sql` e `02_reservas.sql` e `database/seed/seed_reservas.sql` no SSMS / Azure Data Studio.)*

Comandos úteis em `hotelgest/backend/src/HotelGest.Api`:
- Auditoria nocturna (fecho do dia): `dotnet run -- fecho-dia`
- Documentação Swagger: `http://localhost:5000/api/docs`

### 3. Testes Automáticos (Backend — requer Docker aberto)

```bash
cd hotelgest/backend
dotnet test
```

*(Em Windows sem Docker, pode definir `HOTELGEST_TEST_CONNECTION_STRING` para apontar para o LocalDB.)*

### 4. Frontend (React + Vite)

```bash
cd hotelgest/frontend
npm install
npm run dev
```

---

## Segurança e Backup do SQL Server

Consultar [database/scripts/00_security_and_backup.sql](database/scripts/00_security_and_backup.sql) para criar o utilizador de aplicação com privilégios limitados (`hotelgest_app`) e exemplos de `BACKUP DATABASE` / `RESTORE DATABASE`.

---

## Utilizadores de Teste (Desenvolvimento)

| Perfil | Utilizador | Palavra-passe | Rota após login |
|---|---|---|---|
| `administrador` | `admin` | `admin123` | `/admin` |
| `recepcionista` | `recepcao1` | `recepcao123` | `/reservas` |
| `gestor` | `gestor1` | `gestor123` | `/reservas` |
| `empregado_mesa` | `mesa1` | `mesa123` | `/restaurante` |
| `cozinha` | `cozinha1` | `cozinha123` | `/restaurante` |
| `governanta` | `governanta1` | `governanta123` | `/housekeeping` |
| `limpeza` | `limpeza1` | `limpeza123` | `/housekeeping` |
| `tecnico_manutencao` | `manutencao1` | `manutencao123` | `/housekeeping` |
| `gestor_rh` | `rh1` | `rh123456` | `/rh-financeiro` |
| `contabilista` | `contabilista1` | `contabilista123` | `/rh-financeiro` |

---

## Contrato de Integração

Consultar [docs/INTEGRACAO.md](docs/INTEGRACAO.md) para detalhes de schemas, migrações e integração dos módulos M2, M3 e M4.
