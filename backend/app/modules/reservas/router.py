"""Router do Módulo 1: Reservas e Recepção (/api/reservas)."""

import csv
import io
from datetime import date, timedelta
from typing import Any

from fastapi import APIRouter, Depends, HTTPException, Query, status
from fastapi.responses import StreamingResponse
from sqlalchemy import and_, func, or_, select
from sqlalchemy.orm import Session

from app.core.db import get_db
from app.core.dependencies import CurrentUser, require_perfil
from app.modules.reservas.models import (
    Cliente,
    Hospedagem,
    Pagamento,
    Quarto,
    Reserva,
    Tarifa,
    TipoQuarto,
)
from app.modules.reservas.schemas import (
    CheckinRequest,
    CheckoutRequest,
    ClienteCreate,
    ClienteOut,
    ClienteUpdate,
    ContaHospedagemOut,
    HospedagemOut,
    PagamentoCreate,
    PagamentoOut,
    PaginatedResponse,
    QuartoCreate,
    QuartoEstadoPatch,
    QuartoOut,
    QuartoUpdate,
    ReservaCancelamentoOut,
    ReservaCreate,
    ReservaOut,
    ReservaUpdate,
    TarifaCreate,
    TarifaOut,
    TarifaUpdate,
    TipoQuartoCreate,
    TipoQuartoOut,
    TipoQuartoUpdate,
)
from app.modules.reservas.services import (
    alterar_estado_quarto,
    calcular_conta_alojamento,
    calcular_valor_reserva,
    cancelar_reserva,
    confirmar_reserva,
    criar_reserva,
    listar_quartos_disponiveis,
    obter_hospedagem_activa,
    realizar_checkin,
    realizar_checkout,
    verificar_sobreposicao_quarto,
)

router = APIRouter(prefix="/api/reservas", tags=["M1 - Reservas e Recepção"])

_M1_READ = Depends(require_perfil("recepcionista", "gestor", "administrador"))
_M1_WRITE = Depends(require_perfil("recepcionista", "gestor"))
_M1_TARIFAS_WRITE = Depends(require_perfil("gestor", "administrador"))


def _func_id(user: CurrentUser) -> int:
    return user.id_funcionario if user.id_funcionario is not None else user.id_utilizador


def _reserva_to_out(r: Reserva) -> ReservaOut:
    return ReservaOut(
        id_reserva=r.id_reserva,
        codigo=r.codigo,
        id_cliente=r.id_cliente,
        cliente_nome=r.cliente.nome if r.cliente else None,
        cliente_bi=r.cliente.bi_passaporte if r.cliente else None,
        id_quarto=r.id_quarto,
        quarto_numero=r.quarto.numero if r.quarto else None,
        tipo_designacao=r.quarto.tipo_quarto.designacao if r.quarto and r.quarto.tipo_quarto else None,
        data_entrada=r.data_entrada,
        data_saida=r.data_saida,
        n_hospedes=r.n_hospedes,
        estado=r.estado,
        valor_total=r.valor_total,
        data_criacao=r.data_criacao,
        id_funcionario=r.id_funcionario,
    )


def _quarto_to_out(q: Quarto) -> QuartoOut:
    return QuartoOut(
        id_quarto=q.id_quarto,
        numero=q.numero,
        andar=q.andar,
        id_tipo=q.id_tipo,
        estado=q.estado,
        tipo_designacao=q.tipo_quarto.designacao if q.tipo_quarto else None,
        capacidade=q.tipo_quarto.capacidade if q.tipo_quarto else None,
    )


def _hospedagem_to_out(h: Hospedagem) -> HospedagemOut:
    return HospedagemOut(
        id_hospedagem=h.id_hospedagem,
        id_reserva=h.id_reserva,
        reserva_codigo=h.reserva.codigo if h.reserva else None,
        id_cliente=h.id_cliente,
        cliente_nome=h.cliente.nome if h.cliente else None,
        id_quarto=h.id_quarto,
        quarto_numero=h.quarto.numero if h.quarto else None,
        tipo_designacao=h.quarto.tipo_quarto.designacao if h.quarto and h.quarto.tipo_quarto else None,
        data_checkin=h.data_checkin,
        data_checkout=h.data_checkout,
        estado=h.estado,
        id_funcionario=h.id_funcionario,
    )


# ------------------------------------------------------------------------------
# PAINEL DE CONTROLO
# ------------------------------------------------------------------------------
@router.get("/painel", dependencies=[_M1_READ])
def obter_painel(db: Session = Depends(get_db)) -> dict[str, Any]:
    hoje = date.today()
    total_quartos = db.scalar(select(func.count(Quarto.id_quarto))) or 0
    livres = db.scalar(select(func.count(Quarto.id_quarto)).where(Quarto.estado == "livre")) or 0
    ocupados = db.scalar(select(func.count(Quarto.id_quarto)).where(Quarto.estado == "ocupado")) or 0
    por_limpar = (
        db.scalar(select(func.count(Quarto.id_quarto)).where(Quarto.estado == "por_limpar")) or 0
    )
    manutencao = (
        db.scalar(select(func.count(Quarto.id_quarto)).where(Quarto.estado == "manutencao")) or 0
    )
    pendentes = (
        db.scalar(select(func.count(Reserva.id_reserva)).where(Reserva.estado == "pendente")) or 0
    )

    chegadas_hoje = list(
        db.scalars(
            select(Reserva)
            .where(
                and_(
                    Reserva.data_entrada == hoje,
                    Reserva.estado.in_(("pendente", "confirmada")),
                )
            )
            .order_by(Reserva.codigo.asc())
        ).all()
    )
    partidas_hoje = list(
        db.scalars(
            select(Reserva)
            .where(and_(Reserva.data_saida == hoje, Reserva.estado == "em_curso"))
            .order_by(Reserva.codigo.asc())
        ).all()
    )

    ocupacao_semana = []
    for offset in range(7):
        dia = hoje + timedelta(days=offset)
        reservados = (
            db.scalar(
                select(func.count(func.distinct(Reserva.id_quarto))).where(
                    and_(
                        Reserva.estado.in_(("confirmada", "em_curso", "pendente")),
                        Reserva.data_entrada <= dia,
                        Reserva.data_saida > dia,
                    )
                )
            )
            or 0
        )
        taxa = round((reservados / total_quartos) * 100, 1) if total_quartos else 0.0
        ocupacao_semana.append({"data": dia.isoformat(), "ocupados": reservados, "taxa": taxa})

    taxa_atual = round((ocupados / total_quartos) * 100, 1) if total_quartos else 0.0
    return {
        "total_quartos": total_quartos,
        "livres": livres,
        "ocupados": ocupados,
        "por_limpar": por_limpar,
        "manutencao": manutencao,
        "reservas_pendentes": pendentes,
        "taxa_ocupacao": taxa_atual,
        "chegadas_hoje": [_reserva_to_out(r) for r in chegadas_hoje],
        "partidas_hoje": [_reserva_to_out(r) for r in partidas_hoje],
        "ocupacao_semana": ocupacao_semana,
    }


# ------------------------------------------------------------------------------
# CLIENTES
# ------------------------------------------------------------------------------
@router.get("/clientes", response_model=PaginatedResponse, dependencies=[_M1_READ])
def listar_clientes(
    q: str | None = None,
    page: int = Query(1, ge=1),
    page_size: int = Query(10, ge=1, le=100),
    db: Session = Depends(get_db),
) -> PaginatedResponse:
    stmt = select(Cliente)
    count_stmt = select(func.count(Cliente.id_cliente))
    if q:
        termo = f"%{q.strip()}%"
        filtro = or_(
            Cliente.nome.ilike(termo),
            Cliente.bi_passaporte.ilike(termo),
            Cliente.telefone.ilike(termo),
            Cliente.email.ilike(termo),
        )
        stmt = stmt.where(filtro)
        count_stmt = count_stmt.where(filtro)

    total = db.scalar(count_stmt) or 0
    items = list(
        db.scalars(
            stmt.order_by(Cliente.id_cliente.desc())
            .offset((page - 1) * page_size)
            .limit(page_size)
        ).all()
    )
    return PaginatedResponse(
        items=[ClienteOut.model_validate(c) for c in items],
        total=total,
        page=page,
        page_size=page_size,
    )


@router.post(
    "/clientes",
    response_model=ClienteOut,
    status_code=status.HTTP_201_CREATED,
    dependencies=[_M1_WRITE],
)
def criar_cliente(payload: ClienteCreate, db: Session = Depends(get_db)) -> Cliente:
    existente = db.scalar(
        select(Cliente).where(Cliente.bi_passaporte == payload.bi_passaporte.strip())
    )
    if existente:
        raise HTTPException(
            status_code=status.HTTP_409_CONFLICT,
            detail="Já existe um cliente registado com este BI/Passaporte.",
        )
    cliente = Cliente(
        nome=payload.nome.strip(),
        bi_passaporte=payload.bi_passaporte.strip(),
        nacionalidade=payload.nacionalidade.strip(),
        telefone=payload.telefone.strip(),
        email=payload.email,
    )
    db.add(cliente)
    db.commit()
    db.refresh(cliente)
    return cliente


@router.get("/clientes/{id_cliente}", response_model=ClienteOut, dependencies=[_M1_READ])
def obter_cliente(id_cliente: int, db: Session = Depends(get_db)) -> Cliente:
    cliente = db.get(Cliente, id_cliente)
    if cliente is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Cliente não encontrado.")
    return cliente


@router.put("/clientes/{id_cliente}", response_model=ClienteOut, dependencies=[_M1_WRITE])
def actualizar_cliente(
    id_cliente: int, payload: ClienteUpdate, db: Session = Depends(get_db)
) -> Cliente:
    cliente = db.get(Cliente, id_cliente)
    if cliente is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Cliente não encontrado.")
    for campo, valor in payload.model_dump(exclude_unset=True).items():
        setattr(cliente, campo, valor.strip() if isinstance(valor, str) else valor)
    db.commit()
    db.refresh(cliente)
    return cliente


@router.get("/clientes/{id_cliente}/historico", dependencies=[_M1_READ])
def historico_cliente(id_cliente: int, db: Session = Depends(get_db)) -> dict[str, Any]:
    cliente = db.get(Cliente, id_cliente)
    if cliente is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Cliente não encontrado.")
    reservas = list(
        db.scalars(
            select(Reserva)
            .where(Reserva.id_cliente == id_cliente)
            .order_by(Reserva.data_entrada.desc())
        ).all()
    )
    hospedagens = list(
        db.scalars(
            select(Hospedagem)
            .where(Hospedagem.id_cliente == id_cliente)
            .order_by(Hospedagem.data_checkin.desc())
        ).all()
    )
    return {
        "cliente": ClienteOut.model_validate(cliente),
        "reservas": [_reserva_to_out(r) for r in reservas],
        "hospedagens": [_hospedagem_to_out(h) for h in hospedagens],
    }


# ------------------------------------------------------------------------------
# TIPOS DE QUARTO E TARIFAS
# ------------------------------------------------------------------------------
@router.get("/tipos-quarto", response_model=list[TipoQuartoOut], dependencies=[_M1_READ])
def listar_tipos_quarto(db: Session = Depends(get_db)) -> list[TipoQuarto]:
    return list(db.scalars(select(TipoQuarto).order_by(TipoQuarto.id_tipo.asc())).all())


@router.post(
    "/tipos-quarto",
    response_model=TipoQuartoOut,
    status_code=status.HTTP_201_CREATED,
    dependencies=[_M1_TARIFAS_WRITE],
)
def criar_tipo_quarto(payload: TipoQuartoCreate, db: Session = Depends(get_db)) -> TipoQuarto:
    tipo = TipoQuarto(**payload.model_dump())
    db.add(tipo)
    db.commit()
    db.refresh(tipo)
    return tipo


@router.put(
    "/tipos-quarto/{id_tipo}", response_model=TipoQuartoOut, dependencies=[_M1_TARIFAS_WRITE]
)
def actualizar_tipo_quarto(
    id_tipo: int, payload: TipoQuartoUpdate, db: Session = Depends(get_db)
) -> TipoQuarto:
    tipo = db.get(TipoQuarto, id_tipo)
    if tipo is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND, detail="Tipo de quarto não encontrado."
        )
    for campo, valor in payload.model_dump(exclude_unset=True).items():
        setattr(tipo, campo, valor)
    db.commit()
    db.refresh(tipo)
    return tipo


@router.get("/tarifas", response_model=list[TarifaOut], dependencies=[_M1_READ])
def listar_tarifas(
    id_tipo: int | None = None, db: Session = Depends(get_db)
) -> list[Tarifa]:
    stmt = select(Tarifa).order_by(Tarifa.id_tipo.asc(), Tarifa.data_inicio.asc())
    if id_tipo is not None:
        stmt = stmt.where(Tarifa.id_tipo == id_tipo)
    return list(db.scalars(stmt).all())


@router.post(
    "/tarifas",
    response_model=TarifaOut,
    status_code=status.HTTP_201_CREATED,
    dependencies=[_M1_TARIFAS_WRITE],
)
def criar_tarifa(payload: TarifaCreate, db: Session = Depends(get_db)) -> Tarifa:
    if payload.data_fim < payload.data_inicio:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de fim deve ser igual ou posterior à data de início.",
        )
    tarifa = Tarifa(**payload.model_dump())
    db.add(tarifa)
    db.commit()
    db.refresh(tarifa)
    return tarifa


@router.put("/tarifas/{id_tarifa}", response_model=TarifaOut, dependencies=[_M1_TARIFAS_WRITE])
def actualizar_tarifa(
    id_tarifa: int, payload: TarifaUpdate, db: Session = Depends(get_db)
) -> Tarifa:
    tarifa = db.get(Tarifa, id_tarifa)
    if tarifa is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Tarifa não encontrada.")
    for campo, valor in payload.model_dump(exclude_unset=True).items():
        setattr(tarifa, campo, valor)
    if tarifa.data_fim < tarifa.data_inicio:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de fim deve ser igual ou posterior à data de início.",
        )
    db.commit()
    db.refresh(tarifa)
    return tarifa


# ------------------------------------------------------------------------------
# QUARTOS E DISPONIBILIDADE
# ------------------------------------------------------------------------------
@router.get("/quartos", response_model=list[QuartoOut], dependencies=[_M1_READ])
def listar_quartos(
    andar: int | None = None,
    estado: str | None = None,
    id_tipo: int | None = None,
    db: Session = Depends(get_db),
) -> list[QuartoOut]:
    stmt = select(Quarto).order_by(Quarto.andar.asc(), Quarto.numero.asc())
    if andar is not None:
        stmt = stmt.where(Quarto.andar == andar)
    if estado:
        stmt = stmt.where(Quarto.estado == estado)
    if id_tipo is not None:
        stmt = stmt.where(Quarto.id_tipo == id_tipo)
    return [_quarto_to_out(q) for q in db.scalars(stmt).all()]


@router.post(
    "/quartos",
    response_model=QuartoOut,
    status_code=status.HTTP_201_CREATED,
    dependencies=[_M1_TARIFAS_WRITE],
)
def criar_quarto(payload: QuartoCreate, db: Session = Depends(get_db)) -> QuartoOut:
    existente = db.scalar(select(Quarto).where(Quarto.numero == payload.numero.strip()))
    if existente:
        raise HTTPException(
            status_code=status.HTTP_409_CONFLICT,
            detail="Já existe um quarto com este número.",
        )
    quarto = Quarto(**payload.model_dump())
    db.add(quarto)
    db.commit()
    db.refresh(quarto)
    return _quarto_to_out(quarto)


@router.put("/quartos/{id_quarto}", response_model=QuartoOut, dependencies=[_M1_WRITE])
def actualizar_quarto(
    id_quarto: int, payload: QuartoUpdate, db: Session = Depends(get_db)
) -> QuartoOut:
    quarto = db.get(Quarto, id_quarto)
    if quarto is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Quarto não encontrado.")
    for campo, valor in payload.model_dump(exclude_unset=True).items():
        setattr(quarto, campo, valor)
    db.commit()
    db.refresh(quarto)
    return _quarto_to_out(quarto)


@router.patch("/quartos/{id_quarto}/estado", response_model=QuartoOut, dependencies=[_M1_WRITE])
def mudar_estado_quarto(
    id_quarto: int, payload: QuartoEstadoPatch, db: Session = Depends(get_db)
) -> QuartoOut:
    quarto = alterar_estado_quarto(db, id_quarto, payload.estado)
    return _quarto_to_out(quarto)


@router.get("/disponibilidade", dependencies=[_M1_READ])
def consultar_disponibilidade(
    data_entrada: date,
    data_saida: date,
    n_hospedes: int = Query(1, ge=1, le=10),
    id_tipo: int | None = None,
    db: Session = Depends(get_db),
) -> list[dict[str, Any]]:
    quartos = listar_quartos_disponiveis(db, data_entrada, data_saida, n_hospedes, id_tipo)
    resultado = []
    for q in quartos:
        valor_total = calcular_valor_reserva(db, q.id_tipo, data_entrada, data_saida)
        resultado.append(
            {
                "id_quarto": q.id_quarto,
                "numero": q.numero,
                "andar": q.andar,
                "id_tipo": q.id_tipo,
                "tipo_designacao": q.tipo_quarto.designacao if q.tipo_quarto else "",
                "capacidade": q.tipo_quarto.capacidade if q.tipo_quarto else 0,
                "estado": q.estado,
                "valor_estimado": valor_total,
            }
        )
    return resultado


# ------------------------------------------------------------------------------
# RESERVAS
# ------------------------------------------------------------------------------
@router.get("/reservas", response_model=PaginatedResponse, dependencies=[_M1_READ])
def listar_reservas(
    q: str | None = None,
    estado: str | None = None,
    data_entrada: date | None = None,
    page: int = Query(1, ge=1),
    page_size: int = Query(10, ge=1, le=100),
    db: Session = Depends(get_db),
) -> PaginatedResponse:
    stmt = select(Reserva).join(Cliente, Reserva.id_cliente == Cliente.id_cliente)
    count_stmt = select(func.count(Reserva.id_reserva)).join(
        Cliente, Reserva.id_cliente == Cliente.id_cliente
    )

    if q:
        termo = f"%{q.strip()}%"
        filtro = or_(
            Reserva.codigo.ilike(termo),
            Cliente.nome.ilike(termo),
            Cliente.bi_passaporte.ilike(termo),
        )
        stmt = stmt.where(filtro)
        count_stmt = count_stmt.where(filtro)
    if estado:
        stmt = stmt.where(Reserva.estado == estado)
        count_stmt = count_stmt.where(Reserva.estado == estado)
    if data_entrada:
        stmt = stmt.where(Reserva.data_entrada == data_entrada)
        count_stmt = count_stmt.where(Reserva.data_entrada == data_entrada)

    total = db.scalar(count_stmt) or 0
    items = list(
        db.scalars(
            stmt.order_by(Reserva.id_reserva.desc())
            .offset((page - 1) * page_size)
            .limit(page_size)
        ).all()
    )
    return PaginatedResponse(
        items=[_reserva_to_out(r) for r in items],
        total=total,
        page=page,
        page_size=page_size,
    )


@router.post("/reservas", response_model=ReservaOut, status_code=status.HTTP_201_CREATED)
def criar_reserva_endpoint(
    payload: ReservaCreate,
    user: CurrentUser = _M1_WRITE,
    db: Session = Depends(get_db),
) -> ReservaOut:
    reserva = criar_reserva(
        db,
        id_cliente=payload.id_cliente,
        id_quarto=payload.id_quarto,
        data_entrada=payload.data_entrada,
        data_saida=payload.data_saida,
        n_hospedes=payload.n_hospedes,
        estado=payload.estado,
        id_funcionario=_func_id(user),
    )
    return _reserva_to_out(reserva)


@router.put("/reservas/{id_reserva}", response_model=ReservaOut)
def alterar_reserva_endpoint(
    id_reserva: int,
    payload: ReservaUpdate,
    user: CurrentUser = _M1_WRITE,
    db: Session = Depends(get_db),
) -> ReservaOut:
    reserva = db.get(Reserva, id_reserva)
    if reserva is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Reserva não encontrada.")
    if reserva.estado not in ("pendente", "confirmada"):
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail=f"Reservas no estado '{reserva.estado}' não podem ser alteradas.",
        )

    novo_quarto_id = payload.id_quarto or reserva.id_quarto
    nova_entrada = payload.data_entrada or reserva.data_entrada
    nova_saida = payload.data_saida or reserva.data_saida
    novos_hospedes = payload.n_hospedes or reserva.n_hospedes

    if nova_saida <= nova_entrada:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de saída deve ser posterior à data de entrada.",
        )

    quarto = db.get(Quarto, novo_quarto_id)
    if quarto is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Quarto não encontrado.")
    if novos_hospedes > quarto.tipo_quarto.capacidade:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="Número de hóspedes excede a capacidade do quarto.",
        )
    if verificar_sobreposicao_quarto(
        db, novo_quarto_id, nova_entrada, nova_saida, excluir_reserva_id=id_reserva
    ):
        raise HTTPException(
            status_code=status.HTTP_409_CONFLICT,
            detail="Existe conflito de datas para o quarto seleccionado.",
        )

    reserva.id_quarto = novo_quarto_id
    reserva.data_entrada = nova_entrada
    reserva.data_saida = nova_saida
    reserva.n_hospedes = novos_hospedes
    reserva.valor_total = calcular_valor_reserva(db, quarto.id_tipo, nova_entrada, nova_saida)
    reserva.id_funcionario = _func_id(user)
    db.commit()
    db.refresh(reserva)
    return _reserva_to_out(reserva)


@router.post("/reservas/{id_reserva}/confirmar", response_model=ReservaOut)
def confirmar_reserva_endpoint(
    id_reserva: int,
    user: CurrentUser = _M1_WRITE,
    db: Session = Depends(get_db),
) -> ReservaOut:
    reserva = confirmar_reserva(db, id_reserva, _func_id(user))
    return _reserva_to_out(reserva)


@router.post("/reservas/{id_reserva}/cancelar", response_model=ReservaCancelamentoOut)
def cancelar_reserva_endpoint(
    id_reserva: int,
    user: CurrentUser = _M1_WRITE,
    db: Session = Depends(get_db),
) -> ReservaCancelamentoOut:
    reserva, sinal_retido, menos_de_24h, msg = cancelar_reserva(db, id_reserva, _func_id(user))
    return ReservaCancelamentoOut(
        reserva=_reserva_to_out(reserva),
        sinal_retido=sinal_retido,
        menos_de_24h=menos_de_24h,
        mensagem=msg,
    )


# ------------------------------------------------------------------------------
# HOSPEDAGENS: CHECK-IN E CHECK-OUT
# ------------------------------------------------------------------------------
@router.get("/hospedagens", response_model=PaginatedResponse, dependencies=[_M1_READ])
def listar_hospedagens(
    estado: str | None = None,
    page: int = Query(1, ge=1),
    page_size: int = Query(10, ge=1, le=100),
    db: Session = Depends(get_db),
) -> PaginatedResponse:
    stmt = select(Hospedagem)
    count_stmt = select(func.count(Hospedagem.id_hospedagem))
    if estado:
        stmt = stmt.where(Hospedagem.estado == estado)
        count_stmt = count_stmt.where(Hospedagem.estado == estado)
    total = db.scalar(count_stmt) or 0
    items = list(
        db.scalars(
            stmt.order_by(Hospedagem.id_hospedagem.desc())
            .offset((page - 1) * page_size)
            .limit(page_size)
        ).all()
    )
    return PaginatedResponse(
        items=[_hospedagem_to_out(h) for h in items],
        total=total,
        page=page,
        page_size=page_size,
    )


@router.post("/hospedagens/checkin", response_model=HospedagemOut, status_code=status.HTTP_201_CREATED)
def checkin_endpoint(
    payload: CheckinRequest,
    user: CurrentUser = _M1_WRITE,
    db: Session = Depends(get_db),
) -> HospedagemOut:
    hosp = realizar_checkin(
        db,
        id_funcionario=_func_id(user),
        id_reserva=payload.id_reserva,
        id_cliente=payload.id_cliente,
        id_quarto=payload.id_quarto,
        data_saida_prevista=payload.data_saida_prevista,
        n_hospedes=payload.n_hospedes,
    )
    return _hospedagem_to_out(hosp)


@router.get(
    "/hospedagens/{id_hospedagem}/conta",
    response_model=ContaHospedagemOut,
    dependencies=[_M1_READ],
)
def obter_conta_hospedagem(id_hospedagem: int, db: Session = Depends(get_db)) -> ContaHospedagemOut:
    conta = calcular_conta_alojamento(db, id_hospedagem)
    return ContaHospedagemOut(**conta)


@router.post("/hospedagens/{id_hospedagem}/checkout", response_model=HospedagemOut)
def checkout_endpoint(
    id_hospedagem: int,
    payload: CheckoutRequest,
    user: CurrentUser = _M1_WRITE,
    db: Session = Depends(get_db),
) -> HospedagemOut:
    hosp = realizar_checkout(
        db,
        id_hospedagem=id_hospedagem,
        id_funcionario=_func_id(user),
        metodo_pagamento=payload.metodo_pagamento,
        valor_pago=payload.valor_pago,
    )
    return _hospedagem_to_out(hosp)


# ------------------------------------------------------------------------------
# PAGAMENTOS
# ------------------------------------------------------------------------------
@router.get("/pagamentos", response_model=PaginatedResponse, dependencies=[_M1_READ])
def listar_pagamentos(
    page: int = Query(1, ge=1),
    page_size: int = Query(10, ge=1, le=100),
    db: Session = Depends(get_db),
) -> PaginatedResponse:
    total = db.scalar(select(func.count(Pagamento.id_pagamento))) or 0
    items = list(
        db.scalars(
            select(Pagamento)
            .order_by(Pagamento.id_pagamento.desc())
            .offset((page - 1) * page_size)
            .limit(page_size)
        ).all()
    )
    out = []
    for p in items:
        res = db.get(Reserva, p.id_reserva) if p.id_reserva else None
        hosp = db.get(Hospedagem, p.id_hospedagem) if p.id_hospedagem else None
        cliente_nome = (
            res.cliente.nome
            if res and res.cliente
            else (hosp.cliente.nome if hosp and hosp.cliente else None)
        )
        out.append(
            PagamentoOut(
                id_pagamento=p.id_pagamento,
                id_reserva=p.id_reserva,
                reserva_codigo=res.codigo if res else None,
                id_hospedagem=p.id_hospedagem,
                cliente_nome=cliente_nome,
                valor=p.valor,
                metodo=p.metodo,
                tipo=p.tipo,
                data_pagamento=p.data_pagamento,
                id_funcionario=p.id_funcionario,
            )
        )
    return PaginatedResponse(items=out, total=total, page=page, page_size=page_size)


@router.post("/pagamentos", response_model=PagamentoOut, status_code=status.HTTP_201_CREATED)
def registar_pagamento(
    payload: PagamentoCreate,
    user: CurrentUser = _M1_WRITE,
    db: Session = Depends(get_db),
) -> PagamentoOut:
    if payload.id_reserva is None and payload.id_hospedagem is None:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="Indique a reserva ou a hospedagem associada ao pagamento.",
        )
    pagamento = Pagamento(
        id_reserva=payload.id_reserva,
        id_hospedagem=payload.id_hospedagem,
        valor=payload.valor,
        metodo=payload.metodo,
        tipo=payload.tipo,
        id_funcionario=_func_id(user),
    )
    db.add(pagamento)
    db.commit()
    db.refresh(pagamento)
    res = db.get(Reserva, pagamento.id_reserva) if pagamento.id_reserva else None
    return PagamentoOut(
        id_pagamento=pagamento.id_pagamento,
        id_reserva=pagamento.id_reserva,
        reserva_codigo=res.codigo if res else None,
        id_hospedagem=pagamento.id_hospedagem,
        cliente_nome=res.cliente.nome if res and res.cliente else None,
        valor=pagamento.valor,
        metodo=pagamento.metodo,
        tipo=pagamento.tipo,
        data_pagamento=pagamento.data_pagamento,
        id_funcionario=pagamento.id_funcionario,
    )


# ------------------------------------------------------------------------------
# RELATÓRIOS E EXPORTAÇÃO CSV
# ------------------------------------------------------------------------------
@router.get("/relatorios/ocupacao", dependencies=[_M1_READ])
def relatorio_ocupacao(
    data_inicio: date,
    data_fim: date,
    db: Session = Depends(get_db),
) -> dict[str, Any]:
    if data_fim < data_inicio:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de fim deve ser igual ou posterior à data de início.",
        )
    total_quartos = db.scalar(select(func.count(Quarto.id_quarto))) or 0
    dias = []
    dia = data_inicio
    while dia <= data_fim:
        ocupados = (
            db.scalar(
                select(func.count(func.distinct(Reserva.id_quarto))).where(
                    and_(
                        Reserva.estado.in_(("confirmada", "em_curso", "concluida")),
                        Reserva.data_entrada <= dia,
                        Reserva.data_saida > dia,
                    )
                )
            )
            or 0
        )
        taxa = round((ocupados / total_quartos) * 100, 1) if total_quartos else 0.0
        dias.append(
            {
                "data": dia.isoformat(),
                "quartos_ocupados": ocupados,
                "total_quartos": total_quartos,
                "taxa_ocupacao": taxa,
            }
        )
        dia += timedelta(days=1)

    media_taxa = round(sum(d["taxa_ocupacao"] for d in dias) / len(dias), 1) if dias else 0.0
    return {"data_inicio": data_inicio, "data_fim": data_fim, "media_taxa": media_taxa, "dias": dias}


@router.get("/relatorios/reservas.csv", dependencies=[_M1_READ])
def exportar_reservas_csv(
    data_inicio: date | None = None,
    data_fim: date | None = None,
    db: Session = Depends(get_db),
) -> StreamingResponse:
    stmt = select(Reserva).order_by(Reserva.data_entrada.desc())
    if data_inicio:
        stmt = stmt.where(Reserva.data_entrada >= data_inicio)
    if data_fim:
        stmt = stmt.where(Reserva.data_entrada <= data_fim)
    reservas = list(db.scalars(stmt).all())

    buffer = io.StringIO()
    writer = csv.writer(buffer, delimiter=";")
    writer.writerow(
        ["Código", "Cliente", "BI/Passaporte", "Quarto", "Entrada", "Saída", "Hóspedes", "Estado", "Total (Kz)"]
    )
    for r in reservas:
        writer.writerow(
            [
                r.codigo,
                r.cliente.nome if r.cliente else "",
                r.cliente.bi_passaporte if r.cliente else "",
                r.quarto.numero if r.quarto else "",
                r.data_entrada.isoformat(),
                r.data_saida.isoformat(),
                r.n_hospedes,
                r.estado,
                r.valor_total,
            ]
        )

    buffer.seek(0)
    return StreamingResponse(
        iter([buffer.getvalue()]),
        media_type="text/csv; charset=utf-8",
        headers={"Content-Disposition": "attachment; filename=reservas_hotelgest.csv"},
    )


# ------------------------------------------------------------------------------
# ENDPOINTS DE INTEGRAÇÃO COM OUTROS MÓDULOS (Secção 9 / docs/INTEGRACAO.md)
# ------------------------------------------------------------------------------
@router.get(
    "/integracao/quartos/{id_quarto}",
    response_model=QuartoOut,
    dependencies=[
        Depends(
            require_perfil(
                "recepcionista",
                "gestor",
                "administrador",
                "governanta",
                "limpeza",
                "tecnico_manutencao",
            )
        )
    ],
)
def integracao_obter_quarto(id_quarto: int, db: Session = Depends(get_db)) -> QuartoOut:
    """Contrato de integração: devolve os dados e estado actual de um quarto."""
    quarto = db.get(Quarto, id_quarto)
    if quarto is None:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="Quarto não encontrado.")
    return _quarto_to_out(quarto)


@router.patch(
    "/integracao/quartos/{id_quarto}/estado",
    response_model=QuartoOut,
    dependencies=[
        Depends(
            require_perfil(
                "recepcionista",
                "gestor",
                "administrador",
                "governanta",
                "limpeza",
                "tecnico_manutencao",
            )
        )
    ],
)
def integracao_alterar_estado_quarto(
    id_quarto: int, payload: QuartoEstadoPatch, db: Session = Depends(get_db)
) -> QuartoOut:
    """Contrato de integração (usado pelo M3): por_limpar -> livre, livre -> manutencao."""
    quarto = alterar_estado_quarto(db, id_quarto, payload.estado)
    return _quarto_to_out(quarto)


@router.get(
    "/integracao/hospedagens/activa",
    response_model=HospedagemOut,
    dependencies=[
        Depends(
            require_perfil(
                "recepcionista",
                "gestor",
                "administrador",
                "empregado_mesa",
                "cozinha",
            )
        )
    ],
)
def integracao_hospedagem_activa(
    quarto: int = Query(..., description="ID do quarto"),
    db: Session = Depends(get_db),
) -> HospedagemOut:
    """Contrato de integração (usado pelo M2 para lançar consumos)."""
    hosp = obter_hospedagem_activa(db, quarto)
    if hosp is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail="Não existe hospedagem activa para este quarto.",
        )
    return _hospedagem_to_out(hosp)


@router.get(
    "/integracao/hospedagens/{id_hospedagem}/conta-alojamento",
    response_model=ContaHospedagemOut,
    dependencies=[
        Depends(
            require_perfil(
                "recepcionista",
                "gestor",
                "administrador",
                "contabilista",
                "gestor_rh",
            )
        )
    ],
)
def integracao_conta_alojamento(
    id_hospedagem: int, db: Session = Depends(get_db)
) -> ContaHospedagemOut:
    """Contrato de integração (usado pelo M4 para facturar): noites, tarifa, total."""
    conta = calcular_conta_alojamento(db, id_hospedagem)
    return ContaHospedagemOut(**conta)
