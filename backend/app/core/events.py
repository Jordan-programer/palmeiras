"""Bus de eventos em memória e tabela outbox evento_integracao para comunicação entre módulos."""

from collections import defaultdict
from collections.abc import Callable
from datetime import datetime, timezone
import json
from typing import Any

from sqlalchemy import Boolean, DateTime, Integer, String, Text
from sqlalchemy.orm import Mapped, Session, mapped_column

from app.core.db import Base


class EventoIntegracao(Base):
    """Tabela outbox partilhada para eventos de integração entre módulos."""

    __tablename__ = "evento_integracao"

    id_evento: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    tipo: Mapped[str] = mapped_column(String(80), nullable=False, index=True)
    payload_json: Mapped[str] = mapped_column(Text, nullable=False)
    criado_em: Mapped[datetime] = mapped_column(
        DateTime(timezone=True), default=lambda: datetime.now(timezone.utc), nullable=False
    )
    processado: Mapped[bool] = mapped_column(Boolean, default=False, nullable=False, index=True)


EventHandler = Callable[[dict[str, Any]], None]
_subscribers: dict[str, list[EventHandler]] = defaultdict(list)


def subscribe(event_type: str, handler: EventHandler) -> None:
    """Regista um subscritor síncrono para um tipo de evento (usado por M2/M3/M4)."""
    if handler not in _subscribers[event_type]:
        _subscribers[event_type].append(handler)


def publish(db: Session, event_type: str, payload: dict[str, Any]) -> EventoIntegracao:
    """Grava o evento na tabela outbox evento_integracao e notifica subscritores locais."""
    evento = EventoIntegracao(
        tipo=event_type,
        payload_json=json.dumps(payload, ensure_ascii=False, default=str),
        processado=False,
    )
    db.add(evento)
    db.flush()

    for handler in _subscribers.get(event_type, []):
        handler(payload)

    return evento
