# HotelGest — Palmeiras Suite Hotel (Módulo 1: Reservas e Recepção)

Projecto académico de Programação WEB (UNIA, 4º ano).  
Inclui o **Site Público** (PT / EN), **Autenticação Comum** (partilhada pelos 4 módulos) e o **Módulo 1: Reservas e Recepção**.

---

## 1. Como Correr Localmente

### Backend (FastAPI + SQLite)

```bash
cd hotelgest/backend
python -m venv .venv
.\.venv\Scripts\activate
pip install -r requirements.txt
copy .env.example .env
alembic upgrade head
python -m app.seed
uvicorn app.main:app --reload
```

- API disponível em: `http://127.0.0.1:8000`
- Documentação Swagger / OpenAPI: `http://127.0.0.1:8000/docs`

### Frontend (React + Vite + TypeScript)

```bash
cd hotelgest/frontend
npm install
npm run dev
```

- Site e aplicação disponíveis em: `http://localhost:5173`

### Executar Testes (Backend)

```bash
cd hotelgest/backend
.\.venv\Scripts\python.exe -m pytest -v
```

---

## 2. Utilizadores de Teste (Seed)

| Perfil | Utilizador | Palavra-passe | Rota Inicial |
|---|---|---|---|
| `administrador` | `admin` | `Admin123!` | `/admin` |
| `recepcionista` | `recepcao` | `Recepcao123!` | `/reservas` |
| `gestor` | `gestor` | `Gestor123!` | `/reservas` |
| `empregado_mesa` | `mesa` | `Mesa123!` | `/restaurante` |
| `cozinha` | `cozinha` | `Cozinha123!` | `/restaurante` |
| `governanta` | `governanta` | `Governanta123!` | `/housekeeping` |
| `limpeza` | `limpeza` | `Limpeza123!` | `/housekeeping` |
| `tecnico_manutencao` | `manutencao` | `Manutencao123!` | `/housekeeping` |
| `gestor_rh` | `rh` | `Rh123!` | `/rh-financeiro` |
| `contabilista` | `contabilidade` | `Contabilidade123!` | `/rh-financeiro` |

---

## 3. Mapa de Rotas

### Site Público (sem login)
- `/` — Início (Hero, pesquisa de disponibilidade, missão, 6 suítes, gastronomia, experiências, rodapé)
- `/quartos` — Catálogo de Quartos e Suítes (tarifas época baixa/alta)
- `/restaurantes` — Restaurantes e Bares
- `/eventos` — Reuniões e Eventos (salas e pedido de proposta)
- `/spa` — Spa e Ginásio
- `/viagens` — Viagens e Experiências
- `/contacto` — Contacto e Localização
- `/sobre`, `/servicos`, `/novidades` — Páginas institucionais
- `/reservar` — Motor de reservas online em 3 passos
- `/consultar-reserva` — Consulta de reserva por código `PSH-AAAA-XXXX`

### Área Interna (autenticada)
- `/login` — Autenticação comum
- `/admin` — Visão transversal do Administrador
- `/reservas` — Painel do M1 (`/reservas/mapa`, `/reservas/disponibilidade`, `/reservas/lista`, `/reservas/checkin`, `/reservas/checkout`, `/reservas/clientes`, `/reservas/quartos-tarifas`, `/reservas/pagamentos`, `/reservas/relatorios`)
- `/restaurante`, `/housekeeping`, `/rh-financeiro` — Placeholders protegidos para os restantes módulos

---

## 4. Substituir as Imagens Placeholder

As imagens actuais em `frontend/public/img/` são placeholders originais gerados localmente.  
Para substituir por fotografias reais ou com licença livre, troque os ficheiros mantendo os mesmos nomes:

- `hero-por-do-sol.jpg`, `fachada.jpg`, `terraco.jpg`
- `junior-suite.jpg`, `standard-king.jpg`, `standard-twin.jpg`, `deluxe-suite.jpg`, `executive-suite.jpg`, `premium-suite.jpg`
- `restaurante-principal.jpg`, `restaurante-japones.jpg`, `chocolataria.jpg`
- `spa-ginasio.jpg`, `viagens.jpg`, `reunioes-eventos.jpg`

---

## 5. O Que Ficou Como Stub / Para o Grupo

1. **M2 (Restaurante e Serviços), M3 (Housekeeping) e M4 (RH e Financeiro)**: routers de exemplo no backend e páginas placeholder no frontend.
2. **Tabela `funcionario`**: stub mínimo em `backend/app/shared/auth/models.py` (marcado para substituição pela tabela definitiva do M4).
3. **Adaptador de consumos M2**: `backend/app/modules/reservas/adapters/consumos.py` devolve lista vazia por omissão até activar `INTEGRACAO_M2=true`.
4. **Subscritores de eventos**: `core/events.py` já grava na tabela outbox `evento_integracao`; falta ligar os subscritores do M3 (`hospedagem.checkout`) e do M4.
5. **Mapa de localização**: placeholder configurável em `ContactoPage.tsx` (pode ser ligado a Leaflet/Google Maps).

Consulte o contrato completo de integração em `docs/INTEGRACAO.md`.
