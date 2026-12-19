"""Regras de negócio e serviços do Módulo 1: Reservas e Recepção."""

from datetime import date, datetime, time, timedelta, timezone
from typing import Any

from fastapi import HTTPException, status
from sqlalchemy import and_, func, or_, select
from sqlalchemy.orm import Session

from app.core.config import get_settings
from app.modules.reservas.adapters.consumos import obter_consumos
from app.modules.reservas.events import (
    emitir_hospedagem_checkin,
    emitir_hospedagem_checkout,
    emitir_reserva_cancelada,
    emitir_reserva_confirmada,
)
from app.modules.reservas.models import (
    Cliente,
    Hospedagem,
    Pagamento,
    Quarto,
    Reserva,
    Tarifa,
    TipoQuarto,
)

ESTADOS_RESERVA_ACTIVOS = ("pendente", "confirmada", "em_curso")


def _validar_datas_e_capacidade(
    db: Session, id_quarto: int, data_entrada: date, data_saida: date, n_hospedes: int
) -> Quarto:
    """RN1.02: data_saida > data_entrada; n_hospedes <= capacidade do tipo."""
    if data_saida <= data_entrada:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de saída deve ser posterior à data de entrada.",
        )

    quarto = db.get(Quarto, id_quarto)
    if quarto is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail="Quarto não encontrado.",
        )

    tipo = db.get(TipoQuarto, quarto.id_tipo)
    if tipo is None or n_hospedes < 1 or n_hospedes > tipo.capacidade:
        capacidade = tipo.capacidade if tipo else 0
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=f"O número de hóspedes ({n_hospedes}) excede a capacidade da suíte ({capacidade}).",
        )
    return quarto


def verificar_sobreposicao_quarto(
    db: Session,
    id_quarto: int,
    data_entrada: date,
    data_saida: date,
    excluir_reserva_id: int | None = None,
) -> bool:
    """RN1.01: devolve True se existir reserva/hospedagem activa sobreposta (entrada inclusiva, saída exclusiva)."""
    conds = [
        Reserva.id_quarto == id_quarto,
        Reserva.estado.in_(ESTADOS_RESERVA_ACTIVOS),
        Reserva.data_entrada < data_saida,
        Reserva.data_saida > data_entrada,
    ]
    if excluir_reserva_id is not None:
        conds.append(Reserva.id_reserva != excluir_reserva_id)

    conflito = db.scalar(select(Reserva.id_reserva).where(and_(*conds)).limit(1))
    if conflito is not None:
        return True

    # Verifica também hospedagens activas sem reserva associada (walk-in) que ocupam o quarto hoje
    hoje = date.today()
    if data_entrada <= hoje < data_saida:
        hosp_activa = db.scalar(
            select(Hospedagem.id_hospedagem)
            .where(
                and_(
                    Hospedagem.id_quarto == id_quarto,
                    Hospedagem.estado == "activa",
                    Hospedagem.id_reserva.is_(None),
                )
            )
            .limit(1)
        )
        if hosp_activa is not None:
            return True

    return False


def obter_preco_noite(db: Session, id_tipo: int, dia: date) -> int:
    """Obtém a tarifa em vigor para um tipo de quarto numa data específica."""
    tarifas = list(
        db.scalars(
            select(Tarifa).where(
                and_(
                    Tarifa.id_tipo == id_tipo,
                    Tarifa.data_inicio <= dia,
                    Tarifa.data_fim >= dia,
                )
            )
        ).all()
    )
    if tarifas:
        # Se houver sobreposição de tarifas, prioriza época alta ou a mais recente
        tarifas.sort(key=lambda t: (1 if t.epoca == "alta" else 0, t.id_tarifa), reverse=True)
        return tarifas[0].preco_noite

    fallback = db.scalar(
        select(Tarifa).where(Tarifa.id_tipo == id_tipo).order_by(Tarifa.id_tarifa.asc()).limit(1)
    )
    if fallback is None:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="Não existe tarifa configurada para este tipo de suíte.",
        )
    return fallback.preco_noite


def calcular_valor_reserva(
    db: Session, id_tipo: int, data_entrada: date, data_saida: date
) -> int:
    """Soma as tarifas diárias para cada noite em [data_entrada, data_saida)."""
    if data_saida <= data_entrada:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de saída deve ser posterior à data de entrada.",
        )
    total = 0
    dia = data_entrada
    while dia < data_saida:
        total += obter_preco_noite(db, id_tipo, dia)
        dia += timedelta(days=1)
    return total


def gerar_codigo_reserva(db: Session, ano: int | None = None) -> str:
    """Gera código único no formato PSH-AAAA-0001."""
    ano_ref = ano or date.today().year
    prefixo = f"PSH-{ano_ref}-"
    ultimo = db.scalar(
        select(Reserva.codigo)
        .where(Reserva.codigo.like(f"{prefixo}%"))
        .order_by(Reserva.codigo.desc())
        .limit(1)
    )
    seq = 1
    if ultimo:
        try:
            seq = int(ultimo.split("-")[-1]) + 1
        except ValueError:
            seq = 1
    return f"{prefixo}{seq:04d}"


def listar_quartos_disponiveis(
    db: Session,
    data_entrada: date,
    data_saida: date,
    n_hospedes: int = 1,
    id_tipo: int | None = None,
) -> list[Quarto]:
    """Devolve quartos disponíveis para o intervalo e capacidade pedidos (exclui manutenção)."""
    if data_saida <= data_entrada:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de saída deve ser posterior à data de entrada.",
        )

    stmt = (
        select(Quarto)
        .join(TipoQuarto, Quarto.id_tipo == TipoQuarto.id_tipo)
        .where(
            and_(
                Quarto.estado != "manutencao",
                TipoQuarto.capacidade >= n_hospedes,
            )
        )
        .order_by(Quarto.andar.asc(), Quarto.numero.asc())
    )
    if id_tipo is not None:
        stmt = stmt.where(Quarto.id_tipo == id_tipo)

    candidatos = list(db.scalars(stmt).all())
    return [
        q
        for q in candidatos
        if not verificar_sobreposicao_quarto(db, q.id_quarto, data_entrada, data_saida)
    ]


def criar_reserva(
    db: Session,
    *,
    id_cliente: int,
    id_quarto: int,
    data_entrada: date,
    data_saida: date,
    n_hospedes: int,
    estado: str = "confirmada",
    id_funcionario: int | None = None,
) -> Reserva:
    """Cria uma reserva validando RN1.01, RN1.02 e gravando o valor_total calculado."""
    cliente = db.get(Cliente, id_cliente)
    if cliente is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Cliente não encontrado.")

    quarto = _validar_datas_e_capacidade(db, id_quarto, data_entrada, data_saida, n_hospedes)
    if quarto.estado == "manutencao":
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="O quarto seleccionado encontra-se em manutenção.",
        )

    if verificar_sobreposicao_quarto(db, id_quarto, data_entrada, data_saida):
        raise HTTPException(
            status_code=status.HTTP_409_CONFLICT,
            detail="O quarto já possui uma reserva ou hospedagem activa para as datas seleccionadas.",
        )

    valor_total = calcular_valor_reserva(db, quarto.id_tipo, data_entrada, data_saida)
    reserva = Reserva(
        codigo=gerar_codigo_reserva(db, data_entrada.year),
        id_cliente=id_cliente,
        id_quarto=id_quarto,
        data_entrada=data_entrada,
        data_saida=data_saida,
        n_hospedes=n_hospedes,
        estado=estado,
        valor_total=valor_total,
        id_funcionario=id_funcionario,
    )
    db.add(reserva)
    db.flush()

    if estado == "confirmada":
        emitir_reserva_confirmada(
            db,
            id_reserva=reserva.id_reserva,
            codigo=reserva.codigo,
            id_quarto=reserva.id_quarto,
            id_cliente=reserva.id_cliente,
        )

    db.commit()
    db.refresh(reserva)
    return reserva


def confirmar_reserva(db: Session, id_reserva: int, id_funcionario: int | None) -> Reserva:
    reserva = db.get(Reserva, id_reserva)
    if reserva is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Reserva não encontrada.")
    if reserva.estado != "pendente":
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=f"Apenas reservas pendentes podem ser confirmadas (estado actual: {reserva.estado}).",
        )
    reserva.estado = "confirmada"
    if id_funcionario is not None:
        reserva.id_funcionario = id_funcionario

    emitir_reserva_confirmada(
        db,
        id_reserva=reserva.id_reserva,
        codigo=reserva.codigo,
        id_quarto=reserva.id_quarto,
        id_cliente=reserva.id_cliente,
    )
    db.commit()
    db.refresh(reserva)
    return reserva


def cancelar_reserva(
    db: Session, id_reserva: int, id_funcionario: int | None, agora: datetime | None = None
) -> tuple[Reserva, int, bool, str]:
    """RN1.05: cancelamento com menos de 24h da entrada retém o sinal."""
    reserva = db.get(Reserva, id_reserva)
    if reserva is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Reserva não encontrada.")
    if reserva.estado not in ("pendente", "confirmada"):
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=f"Não é possível cancelar uma reserva no estado '{reserva.estado}'.",
        )

    settings = get_settings()
    ref_agora = agora or datetime.now(timezone.utc)
    if ref_agora.tzinfo is None:
        ref_agora = ref_agora.replace(tzinfo=timezone.utc)

    # Hora padrão de check-in 14:00 UTC+1 (13:00 UTC) ou início do dia de entrada
    checkin_previsto = datetime.combine(reserva.data_entrada, time(14, 0), tzinfo=timezone.utc)
    horas_restantes = (checkin_previsto - ref_agora).total_seconds() / 3600.0
    menos_de_24h = horas_restantes < settings.CANCELAMENTO_SEM_PENALIZACAO_HORAS

    total_sinal = (
        db.scalar(
            select(func.coalesce(func.sum(Pagamento.valor), 0)).where(
                and_(Pagamento.id_reserva == id_reserva, Pagamento.tipo == "sinal")
            )
        )
        or 0
    )

    sinal_retido = int(total_sinal) if menos_de_24h else 0
    reserva.estado = "cancelada"
    if id_funcionario is not None:
        reserva.id_funcionario = id_funcionario

    emitir_reserva_cancelada(
        db,
        id_reserva=reserva.id_reserva,
        codigo=reserva.codigo,
        id_quarto=reserva.id_quarto,
        id_cliente=reserva.id_cliente,
        sinal_retido=sinal_retido,
    )
    db.commit()
    db.refresh(reserva)

    msg = (
        f"Reserva cancelada com menos de {settings.CANCELAMENTO_SEM_PENALIZACAO_HORAS}h: "
        f"sinal retido de {sinal_retido} Kz."
        if menos_de_24h and sinal_retido > 0
        else "Reserva cancelada sem retenção de sinal."
    )
    return reserva, sinal_retido, menos_de_24h, msg


def realizar_checkin(
    db: Session,
    *,
    id_funcionario: int,
    id_reserva: int | None = None,
    id_cliente: int | None = None,
    id_quarto: int | None = None,
    data_saida_prevista: date | None = None,
    n_hospedes: int | None = None,
    hoje: date | None = None,
) -> Hospedagem:
    """RN1.03: Check-in a partir de reserva ou walk-in."""
    data_ref = hoje or date.today()

    if id_reserva is not None:
        reserva = db.get(Reserva, id_reserva)
        if reserva is None:
            raise HTTPException(
                status_code=status.HTTP_404_NOT_FOUND, detail="Reserva não encontrada."
            )
        if reserva.estado not in ("pendente", "confirmada"):
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,
                detail=f"Reserva no estado '{reserva.estado}' não permite check-in.",
            )
        if reserva.data_entrada > data_ref:
            raise HTTPException(
                status_code=status.HTTP_400_BAD_REQUEST,
                detail="Não é possível realizar check-in antes da data de entrada prevista.",
            )
        quarto = db.get(Quarto, reserva.id_quarto)
        if quarto is None or quarto.estado != "livre":
            estado_atual = quarto.estado if quarto else "desconhecido"
            raise HTTPException(
                status_code=status.HTTP_409_CONFLICT,
                detail=f"O quarto não está livre para check-in (estado actual: {estado_atual}).",
            )

        quarto.estado = "ocupado"
        reserva.estado = "em_curso"
        hospedagem = Hospedagem(
            id_reserva=reserva.id_reserva,
            id_cliente=reserva.id_cliente,
            id_quarto=reserva.id_quarto,
            data_checkin=datetime.now(timezone.utc),
            estado="activa",
            id_funcionario=id_funcionario,
        )
        db.add(hospedagem)
        db.flush()

        emitir_hospedagem_checkin(
            db,
            id_hospedagem=hospedagem.id_hospedagem,
            id_quarto=hospedagem.id_quarto,
            id_cliente=hospedagem.id_cliente,
            id_reserva=hospedagem.id_reserva,
        )
        db.commit()
        db.refresh(hospedagem)
        return hospedagem

    # Walk-in sem reserva prévia
    if id_cliente is None or id_quarto is None or data_saida_prevista is None:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="Para walk-in indique cliente, quarto e data de saída prevista.",
        )

    hospedes = n_hospedes or 1
    quarto = _validar_datas_e_capacidade(db, id_quarto, data_ref, data_saida_prevista, hospedes)
    if quarto.estado != "livre":
        raise HTTPException(
            status_code=status.HTTP_409_CONFLICT,
            detail=f"O quarto {quarto.numero} não está livre (estado: {quarto.estado}).",
        )
    if verificar_sobreposicao_quarto(db, id_quarto, data_ref, data_saida_prevista):
        raise HTTPException(
            status_code=status.HTTP_409_CONFLICT,
            detail="O quarto tem uma reserva sobreposta para este período.",
        )

    valor_total = calcular_valor_reserva(db, quarto.id_tipo, data_ref, data_saida_prevista)
    reserva_walkin = Reserva(
        codigo=gerar_codigo_reserva(db, data_ref.year),
        id_cliente=id_cliente,
        id_quarto=id_quarto,
        data_entrada=data_ref,
        data_saida=data_saida_prevista,
        n_hospedes=hospedes,
        estado="em_curso",
        valor_total=valor_total,
        id_funcionario=id_funcionario,
    )
    db.add(reserva_walkin)
    db.flush()

    quarto.estado = "ocupado"
    hospedagem = Hospedagem(
        id_reserva=reserva_walkin.id_reserva,
        id_cliente=id_cliente,
        id_quarto=id_quarto,
        data_checkin=datetime.now(timezone.utc),
        estado="activa",
        id_funcionario=id_funcionario,
    )
    db.add(hospedagem)
    db.flush()

    emitir_hospedagem_checkin(
        db,
        id_hospedagem=hospedagem.id_hospedagem,
        id_quarto=hospedagem.id_quarto,
        id_cliente=hospedagem.id_cliente,
        id_reserva=hospedagem.id_reserva,
    )
    db.commit()
    db.refresh(hospedagem)
    return hospedagem


def calcular_conta_alojamento(db: Session, id_hospedagem: int) -> dict[str, Any]:
    """Função de integração (M1/M4): calcula noites, alojamento, consumos e saldo."""
    hospedagem = db.get(Hospedagem, id_hospedagem)
    if hospedagem is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND, detail="Hospedagem não encontrada."
        )

    quarto = db.get(Quarto, hospedagem.id_quarto)
    cliente = db.get(Cliente, hospedagem.id_cliente)

    if hospedagem.id_reserva and hospedagem.reserva:
        data_in = hospedagem.reserva.data_entrada
        data_out = hospedagem.reserva.data_saida
        noites = max(1, (data_out - data_in).days)
        valor_alojamento = hospedagem.reserva.valor_total
    else:
        data_in = hospedagem.data_checkin.date()
        data_out = (hospedagem.data_checkout.date() if hospedagem.data_checkout else date.today())
        noites = max(1, (data_out - data_in).days)
        valor_alojamento = calcular_valor_reserva(
            db, quarto.id_tipo, data_in, data_in + timedelta(days=noites)
        )

    consumos = obter_consumos(id_hospedagem)
    total_consumos = sum(c.subtotal for c in consumos)

    pagamentos_cond = or_(
        Pagamento.id_hospedagem == id_hospedagem,
        Pagamento.id_reserva == hospedagem.id_reserva if hospedagem.id_reserva else False,
    )
    total_ja_pago = int(
        db.scalar(select(func.coalesce(func.sum(Pagamento.valor), 0)).where(pagamentos_cond)) or 0
    )

    total_geral = valor_alojamento + total_consumos
    saldo_a_pagar = max(0, total_geral - total_ja_pago)

    return {
        "id_hospedagem": hospedagem.id_hospedagem,
        "quarto_numero": quarto.numero if quarto else "",
        "cliente_nome": cliente.nome if cliente else "",
        "noites": noites,
        "valor_alojamento": valor_alojamento,
        "consumos": [
            {
                "descricao": c.descricao,
                "quantidade": c.quantidade,
                "valor_unitario": c.valor_unitario,
                "subtotal": c.subtotal,
                "data": c.data,
            }
            for c in consumos
        ],
        "total_consumos": total_consumos,
        "total_ja_pago": total_ja_pago,
        "total_geral": total_geral,
        "saldo_a_pagar": saldo_a_pagar,
    }


def realizar_checkout(
    db: Session,
    *,
    id_hospedagem: int,
    id_funcionario: int,
    metodo_pagamento: str = "tpa",
    valor_pago: int | None = None,
) -> Hospedagem:
    """RN1.04: Encerra hospedagem, regista pagamento final, quarto -> por_limpar, emite evento."""
    hospedagem = db.get(Hospedagem, id_hospedagem)
    if hospedagem is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND, detail="Hospedagem não encontrada."
        )
    if hospedagem.estado != "activa":
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="Esta hospedagem já foi encerrada.",
        )

    conta = calcular_conta_alojamento(db, id_hospedagem)
    montante = conta["saldo_a_pagar"] if valor_pago is None else valor_pago

    if montante > 0:
        pagamento = Pagamento(
            id_reserva=hospedagem.id_reserva,
            id_hospedagem=hospedagem.id_hospedagem,
            valor=montante,
            metodo=metodo_pagamento,
            tipo="final",
            id_funcionario=id_funcionario,
        )
        db.add(pagamento)

    hospedagem.data_checkout = datetime.now(timezone.utc)
    hospedagem.estado = "encerrada"

    quarto = db.get(Quarto, hospedagem.id_quarto)
    if quarto:
        quarto.estado = "por_limpar"

    if hospedagem.id_reserva:
        reserva = db.get(Reserva, hospedagem.id_reserva)
        if reserva:
            reserva.estado = "concluida"

    emitir_hospedagem_checkout(
        db,
        id_hospedagem=hospedagem.id_hospedagem,
        id_quarto=hospedagem.id_quarto,
        id_cliente=hospedagem.id_cliente,
        total_alojamento=conta["valor_alojamento"],
        total_consumos=conta["total_consumos"],
    )

    db.commit()
    db.refresh(hospedagem)
    return hospedagem


# ==============================================================================
# Funções Python equivalentes aos endpoints de integração (Secção 9)
# ==============================================================================
def obter_hospedagem_activa(db: Session, id_quarto: int) -> Hospedagem | None:
    """Devolve a hospedagem activa de um quarto (usado pelo M2 no mesmo processo)."""
    return db.scalar(
        select(Hospedagem)
        .where(and_(Hospedagem.id_quarto == id_quarto, Hospedagem.estado == "activa"))
        .limit(1)
    )


def alterar_estado_quarto(db: Session, id_quarto: int, novo_estado: str) -> Quarto:
    """Altera o estado de um quarto (usado pelo M3: por_limpar -> livre, livre -> manutencao)."""
    estados_validos = {"livre", "ocupado", "por_limpar", "manutencao"}
    if novo_estado not in estados_validos:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=f"Estado de quarto inválido: {novo_estado}.",
        )
    quarto = db.get(Quarto, id_quarto)
    if quarto is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND, detail="Quarto não encontrado."
        )
    quarto.estado = novo_estado
    db.commit()
    db.refresh(quarto)
    return quarto
