"""Emissão de eventos de integração do Módulo 1 (Reservas e Recepção)."""

from sqlalchemy.orm import Session

from app.core.events import EventoIntegracao, publish


def emitir_reserva_confirmada(
    db: Session, *, id_reserva: int, codigo: str, id_quarto: int, id_cliente: int
) -> EventoIntegracao:
    return publish(
        db,
        "reserva.confirmada",
        {
            "id_reserva": id_reserva,
            "codigo": codigo,
            "id_quarto": id_quarto,
            "id_cliente": id_cliente,
        },
    )


def emitir_reserva_cancelada(
    db: Session,
    *,
    id_reserva: int,
    codigo: str,
    id_quarto: int,
    id_cliente: int,
    sinal_retido: int,
) -> EventoIntegracao:
    return publish(
        db,
        "reserva.cancelada",
        {
            "id_reserva": id_reserva,
            "codigo": codigo,
            "id_quarto": id_quarto,
            "id_cliente": id_cliente,
            "sinal_retido": sinal_retido,
        },
    )


def emitir_hospedagem_checkin(
    db: Session, *, id_hospedagem: int, id_quarto: int, id_cliente: int, id_reserva: int | None
) -> EventoIntegracao:
    return publish(
        db,
        "hospedagem.checkin",
        {
            "id_hospedagem": id_hospedagem,
            "id_quarto": id_quarto,
            "id_cliente": id_cliente,
            "id_reserva": id_reserva,
        },
    )


def emitir_hospedagem_checkout(
    db: Session,
    *,
    id_hospedagem: int,
    id_quarto: int,
    id_cliente: int,
    total_alojamento: int,
    total_consumos: int,
) -> EventoIntegracao:
    return publish(
        db,
        "hospedagem.checkout",
        {
            "id_hospedagem": id_hospedagem,
            "id_quarto": id_quarto,
            "id_cliente": id_cliente,
            "total_alojamento": total_alojamento,
            "total_consumos": total_consumos,
        },
    )
