# Contrato de Integração — Sistema HotelGest (M1–M4)

Este documento define o contrato técnico para integrar os **4 módulos** do sistema **HotelGest** (Palmeiras Suite Hotel, UNIA 4º ano) num único backend FastAPI, numa única base de dados SQLite e numa única aplicação React.

---

## 1. Prefixos de API por Módulo

Cada módulo regista o seu router em `backend/app/main.py` com o respectivo prefixo:

| Módulo | Prefixo | Estado |
|---|---|---|
| Autenticação Comum | `/api/auth` | Implementado (partilhado) |
| Site Público | `/api/public` | Implementado |
| M1 — Reservas e Recepção | `/api/reservas` | Implementado |
| M2 — Restaurante e Serviços | `/api/restaurante` | Router de exemplo (stub) |
| M3 — Housekeeping e Manutenção | `/api/housekeeping` | Router de exemplo (stub) |
| M4 — Recursos Humanos e Financeiro | `/api/rh-financeiro` | Router de exemplo (stub) |

---

## 2. Endpoints de Integração Expostos pelo M1

Todos os endpoints estão protegidos por JWT e `require_perfil(...)` e documentados automaticamente no Swagger/OpenAPI (`/docs`):

- **`GET /api/reservas/integracao/quartos/{id_quarto}`**
  Devolve os dados e o estado actual do quarto (`livre`, `ocupado`, `por_limpar`, `manutencao`).
  Perfis permitidos: `recepcionista`, `gestor`, `administrador`, `governanta`, `limpeza`, `tecnico_manutencao`.

- **`PATCH /api/reservas/integracao/quartos/{id_quarto}/estado`**
  Corpo: `{"estado": "livre" | "por_limpar" | "manutencao" | "ocupado"}`
  Usado pelo **M3** para marcar um quarto como `livre` após limpeza ou `manutencao` após abertura de ordem de trabalho.

- **`GET /api/reservas/integracao/hospedagens/activa?quarto={id_quarto}`**
  Devolve a hospedagem activa (`estado = "activa"`) do quarto indicado.
  Usado pelo **M2** para associar consumos de restaurante/bar à conta do hóspede.

- **`GET /api/reservas/integracao/hospedagens/{id_hospedagem}/conta-alojamento`**
  Devolve `{ id_hospedagem, quarto_numero, cliente_nome, noites, valor_alojamento, consumos, total_consumos, total_ja_pago, total_geral, saldo_a_pagar }`.
  Usado pelo **M4** para emissão de factura consolidada.

---

## 3. Funções Python Equivalentes (Chamadas no Mesmo Processo)

Em `backend/app/modules/reservas/services.py`:

```python
obter_hospedagem_activa(db: Session, id_quarto: int) -> Hospedagem | None
alterar_estado_quarto(db: Session, id_quarto: int, novo_estado: str) -> Quarto
calcular_conta_alojamento(db: Session, id_hospedagem: int) -> dict[str, Any]
```

---

## 4. Bus de Eventos e Tabela Outbox (`evento_integracao`)

Em `backend/app/core/events.py`:
- `publish(db, event_type, payload)` grava o registo na tabela `evento_integracao(id_evento, tipo, payload_json, criado_em, processado)` e invoca subscritores síncronos registados com `subscribe(event_type, handler)`.

Eventos emitidos pelo **M1**:
1. `reserva.confirmada` (`id_reserva`, `codigo`, `id_quarto`, `id_cliente`)
2. `reserva.cancelada` (`id_reserva`, `codigo`, `id_quarto`, `id_cliente`, `sinal_retido`)
3. `hospedagem.checkin` (`id_hospedagem`, `id_quarto`, `id_cliente`, `id_reserva`)
4. `hospedagem.checkout` (`id_hospedagem`, `id_quarto`, `id_cliente`, `total_alojamento`, `total_consumos`)

**Como o M3 e o M4 subscrevem:**
```python
from app.core.events import subscribe

def ao_fazer_checkout(payload: dict) -> None:
    # M3: criar tarefa de limpeza para payload["id_quarto"]
    # M4: gerar factura para payload["id_hospedagem"]
    pass

subscribe("hospedagem.checkout", ao_fazer_checkout)
```

---

## 5. Adaptador de Consumos do M2

Em `backend/app/modules/reservas/adapters/consumos.py`:
- A função `obter_consumos(id_hospedagem)` devolve `[]` por omissão (stub).
- Quando `INTEGRACAO_M2=true` no `.env`, consulta `GET {M2_BASE_URL}/integracao/hospedagens/{id_hospedagem}/consumos` e soma os consumos ao check-out do M1.

---

## 6. Substituição do Stub `funcionario` pelo M4

A tabela `funcionario(id_funcionario, nome, email, estado)` em `backend/app/shared/auth/models.py` é um **stub mínimo** criado para satisfazer as chaves estrangeiras `id_funcionario` nas tabelas `utilizador`, `reserva`, `hospedagem` e `pagamento`.

Quando o **M4** implementar a tabela definitiva `funcionario`:
1. Remover a classe `Funcionario` de `backend/app/shared/auth/models.py` e importar a definitiva do M4 (`app.modules.rh_financeiro.models.Funcionario`).
2. Manter o nome da tabela `funcionario` e a PK inteira `id_funcionario` para preservar compatibilidade com as FKs existentes.

---

## 7. Convenções Gerais

- Base de dados: SQLite único (caminho via `DATABASE_URL`), com `PRAGMA foreign_keys=ON`.
- Nomes de tabelas e colunas em `snake_case` e em português.
- Chaves primárias inteiras no formato `id_<tabela>`.
- Datas no formato ISO 8601 (`YYYY-MM-DD` / `YYYY-MM-DDTHH:MM:SSZ`).
- Valores monetários em **inteiros (Kwanzas)** — nunca `Float`.
- Migrações Alembic: cada módulo deve manter revisões ou etiquetas próprias para evitar conflitos ao fundir ramos.
- Frontend: todos os módulos internos devem usar o componente reutilizável `AppShell` (`frontend/src/shared/components/AppShell.tsx`) e proteger as rotas com `ProtectedRoute`.
