"""Router público do site do Palmeiras Suite Hotel (/api/public)."""

from datetime import date
from typing import Any

from fastapi import APIRouter, Depends, HTTPException, Query, status
from sqlalchemy import select
from sqlalchemy.orm import Session

from app.core.config import HOTEL_INFO
from app.core.db import get_db
from app.modules.public.models import MensagemContacto, NewsletterSubscricao
from app.modules.public.schemas import (
    ContactoCreate,
    NewsletterCreate,
    PublicDisponibilidadeItem,
    PublicReservaCreate,
    PublicReservaOut,
    PublicTipoQuartoOut,
)
from app.modules.reservas.models import Cliente, Reserva, Tarifa, TipoQuarto
from app.modules.reservas.services import (
    calcular_valor_reserva,
    criar_reserva,
    listar_quartos_disponiveis,
    obter_preco_noite,
)

router = APIRouter(prefix="/api/public", tags=["Site Público"])


@router.get("/hotel-info")
def obter_hotel_info() -> dict[str, Any]:
    """Devolve os dados institucionais fictícios centralizados no servidor."""
    return HOTEL_INFO


@router.get("/quartos", response_model=list[PublicTipoQuartoOut])
def listar_quartos_publico(db: Session = Depends(get_db)) -> list[PublicTipoQuartoOut]:
    """Lista os 6 tipos de suíte com tarifas em vigor e preços por época."""
    hoje = date.today()
    tipos = list(db.scalars(select(TipoQuarto).order_by(TipoQuarto.id_tipo.asc())).all())
    resultado: list[PublicTipoQuartoOut] = []
    for t in tipos:
        tarifas = list(db.scalars(select(Tarifa).where(Tarifa.id_tipo == t.id_tipo)).all())
        preco_baixa = min((tar.preco_noite for tar in tarifas if tar.epoca == "baixa"), default=0)
        preco_alta = max((tar.preco_noite for tar in tarifas if tar.epoca == "alta"), default=preco_baixa)
        try:
            preco_atual = obter_preco_noite(db, t.id_tipo, hoje)
        except HTTPException:
            preco_atual = preco_baixa
        comodidades = [c.strip() for c in t.comodidades.split(",") if c.strip()]
        resultado.append(
            PublicTipoQuartoOut(
                id_tipo=t.id_tipo,
                designacao=t.designacao,
                descricao=t.descricao,
                capacidade=t.capacidade,
                comodidades=comodidades,
                imagem=t.imagem,
                preco_atual=preco_atual,
                preco_baixa=preco_baixa or preco_atual,
                preco_alta=preco_alta or preco_atual,
            )
        )
    return resultado


@router.get("/disponibilidade", response_model=list[PublicDisponibilidadeItem])
def verificar_disponibilidade_publica(
    data_entrada: date,
    data_saida: date,
    n_hospedes: int = Query(1, ge=1, le=10),
    db: Session = Depends(get_db),
) -> list[PublicDisponibilidadeItem]:
    """Consulta disponibilidade agregada por tipo de suíte."""
    if data_saida <= data_entrada:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="A data de saída deve ser posterior à data de entrada.",
        )

    noites = (data_saida - data_entrada).days
    quartos_livres = listar_quartos_disponiveis(db, data_entrada, data_saida, n_hospedes)
    contagem_por_tipo: dict[int, int] = {}
    for q in quartos_livres:
        contagem_por_tipo[q.id_tipo] = contagem_por_tipo.get(q.id_tipo, 0) + 1

    tipos = list(
        db.scalars(
            select(TipoQuarto)
            .where(TipoQuarto.capacidade >= n_hospedes)
            .order_by(TipoQuarto.id_tipo.asc())
        ).all()
    )
    resultado: list[PublicDisponibilidadeItem] = []
    for t in tipos:
        qtd = contagem_por_tipo.get(t.id_tipo, 0)
        if qtd == 0:
            continue
        valor_total = calcular_valor_reserva(db, t.id_tipo, data_entrada, data_saida)
        comodidades = [c.strip() for c in t.comodidades.split(",") if c.strip()]
        resultado.append(
            PublicDisponibilidadeItem(
                id_tipo=t.id_tipo,
                designacao=t.designacao,
                descricao=t.descricao,
                capacidade=t.capacidade,
                comodidades=comodidades,
                imagem=t.imagem,
                quartos_disponiveis=qtd,
                noites=noites,
                valor_total=valor_total,
            )
        )
    return resultado


@router.post("/reservas", response_model=PublicReservaOut, status_code=status.HTTP_201_CREATED)
def criar_reserva_online(
    payload: PublicReservaCreate, db: Session = Depends(get_db)
) -> PublicReservaOut:
    """Cria ou reutiliza o cliente (pelo BI/Passaporte) e cria reserva pendente."""
    quartos = listar_quartos_disponiveis(
        db,
        payload.data_entrada,
        payload.data_saida,
        payload.n_hospedes,
        id_tipo=payload.id_tipo,
    )
    if not quartos:
        raise HTTPException(
            status_code=status.HTTP_409_CONFLICT,
            detail="Não existem suítes disponíveis deste tipo para as datas escolhidas.",
        )

    bi = payload.bi_passaporte.strip()
    cliente = db.scalar(select(Cliente).where(Cliente.bi_passaporte == bi))
    if cliente is None:
        cliente = Cliente(
            nome=payload.nome.strip(),
            bi_passaporte=bi,
            nacionalidade=payload.nacionalidade.strip(),
            telefone=payload.telefone.strip(),
            email=payload.email,
        )
        db.add(cliente)
        db.commit()
        db.refresh(cliente)
    else:
        cliente.nome = payload.nome.strip()
        cliente.nacionalidade = payload.nacionalidade.strip()
        cliente.telefone = payload.telefone.strip()
        cliente.email = payload.email
        db.commit()

    reserva = criar_reserva(
        db,
        id_cliente=cliente.id_cliente,
        id_quarto=quartos[0].id_quarto,
        data_entrada=payload.data_entrada,
        data_saida=payload.data_saida,
        n_hospedes=payload.n_hospedes,
        estado="pendente",
        id_funcionario=None,
    )
    return PublicReservaOut(
        codigo=reserva.codigo,
        estado=reserva.estado,
        tipo_designacao=reserva.quarto.tipo_quarto.designacao,
        quarto_numero=reserva.quarto.numero,
        data_entrada=reserva.data_entrada,
        data_saida=reserva.data_saida,
        n_hospedes=reserva.n_hospedes,
        valor_total=reserva.valor_total,
        cliente_nome=cliente.nome,
        data_criacao=reserva.data_criacao,
    )


@router.get("/reservas/consultar", response_model=PublicReservaOut)
def consultar_reserva_online(
    codigo: str = Query(..., min_length=5),
    verificacao: str = Query(..., min_length=2, description="Apelido ou telefone do hóspede"),
    db: Session = Depends(get_db),
) -> PublicReservaOut:
    """Consulta reserva pelo código PSH-AAAA-XXXX e apelido ou telefone."""
    reserva = db.scalar(select(Reserva).where(Reserva.codigo == codigo.strip().upper()))
    if reserva is None or reserva.cliente is None:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail="Reserva não encontrada. Verifique o código introduzido.",
        )

    termo = verificacao.strip().lower()
    nome_ok = termo in reserva.cliente.nome.lower()
    tel_norm = "".join(ch for ch in reserva.cliente.telefone if ch.isdigit())
    termo_digits = "".join(ch for ch in termo if ch.isdigit())
    tel_ok = bool(termo_digits) and termo_digits in tel_norm

    if not (nome_ok or tel_ok):
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail="Os dados de verificação não correspondem à reserva.",
        )

    return PublicReservaOut(
        codigo=reserva.codigo,
        estado=reserva.estado,
        tipo_designacao=reserva.quarto.tipo_quarto.designacao,
        quarto_numero=reserva.quarto.numero,
        data_entrada=reserva.data_entrada,
        data_saida=reserva.data_saida,
        n_hospedes=reserva.n_hospedes,
        valor_total=reserva.valor_total,
        cliente_nome=reserva.cliente.nome,
        data_criacao=reserva.data_criacao,
    )


@router.post("/newsletter", status_code=status.HTTP_201_CREATED)
def subscrever_newsletter(payload: NewsletterCreate, db: Session = Depends(get_db)) -> dict[str, str]:
    if not payload.consentimento:
        raise HTTPException(
            status_code=status.HTTP_400_BAD_REQUEST,
            detail="É necessário aceitar o consentimento para subscrever.",
        )
    existente = db.scalar(
        select(NewsletterSubscricao).where(NewsletterSubscricao.email == payload.email.lower())
    )
    if existente:
        return {"mensagem": "Este endereço já se encontra subscrito na nossa newsletter."}

    sub = NewsletterSubscricao(email=payload.email.lower(), consentimento=True)
    db.add(sub)
    db.commit()
    return {"mensagem": "Subscrição registada com sucesso. Obrigado."}


@router.post("/contacto", status_code=status.HTTP_201_CREATED)
def enviar_mensagem_contacto(
    payload: ContactoCreate, db: Session = Depends(get_db)
) -> dict[str, str]:
    msg = MensagemContacto(
        nome=payload.nome.strip(),
        email=payload.email,
        assunto=payload.assunto.strip(),
        mensagem=payload.mensagem.strip(),
    )
    db.add(msg)
    db.commit()
    return {"mensagem": "Mensagem recebida. A nossa equipa responderá brevemente."}
