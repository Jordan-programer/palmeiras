"""Testes pytest às regras críticas do Módulo 1, Autenticação, Integração e Site Público."""

from datetime import date, datetime, timedelta, timezone
from fastapi import HTTPException
from fastapi.testclient import TestClient
import pytest
from sqlalchemy import select
from sqlalchemy.orm import Session

from app.core.events import EventoIntegracao
from app.modules.reservas.models import Cliente, Pagamento, Quarto, Reserva, Tarifa, TipoQuarto
from app.modules.reservas.services import (
    calcular_valor_reserva,
    cancelar_reserva,
    criar_reserva,
    realizar_checkin,
    realizar_checkout,
)


def _login_headers(client: TestClient, username: str, password: str) -> dict[str, str]:
    resp = client.post("/api/auth/login", json={"username": username, "password": password})
    assert resp.status_code == 200, resp.text
    token = resp.json()["access_token"]
    return {"Authorization": f"Bearer {token}"}


def test_rn101_sobreposicao_datas_e_saida_exclusiva(db_session: Session) -> None:
    """RN1.01: impede sobreposição no mesmo quarto; permite entrada no mesmo dia da saída."""
    quarto = db_session.scalar(select(Quarto).where(Quarto.estado == "livre").limit(1))
    cliente = db_session.scalar(select(Cliente).limit(1))
    assert quarto is not None and cliente is not None

    d1 = date.today() + timedelta(days=20)
    d2 = d1 + timedelta(days=3)
    criar_reserva(
        db_session,
        id_cliente=cliente.id_cliente,
        id_quarto=quarto.id_quarto,
        data_entrada=d1,
        data_saida=d2,
        n_hospedes=1,
        estado="confirmada",
    )

    # Sobreposição parcial deve falhar com 409
    with pytest.raises(HTTPException) as exc:
        criar_reserva(
            db_session,
            id_cliente=cliente.id_cliente,
            id_quarto=quarto.id_quarto,
            data_entrada=d1 + timedelta(days=1),
            data_saida=d2 + timedelta(days=1),
            n_hospedes=1,
        )
    assert exc.value.status_code == 409

    # Entrada exacta no dia de saída (saída exclusiva) deve ser permitida
    r_seguinte = criar_reserva(
        db_session,
        id_cliente=cliente.id_cliente,
        id_quarto=quarto.id_quarto,
        data_entrada=d2,
        data_saida=d2 + timedelta(days=2),
        n_hospedes=1,
    )
    assert r_seguinte.id_reserva is not None


def test_rn102_datas_invalidas_e_capacidade(db_session: Session) -> None:
    """RN1.02: data_saida > data_entrada e n_hospedes <= capacidade do tipo."""
    quarto = db_session.scalar(
        select(Quarto)
        .join(TipoQuarto, Quarto.id_tipo == TipoQuarto.id_tipo)
        .where(TipoQuarto.capacidade == 2)
        .limit(1)
    )
    cliente = db_session.scalar(select(Cliente).limit(1))
    assert quarto is not None and cliente is not None

    d1 = date.today() + timedelta(days=30)
    with pytest.raises(HTTPException) as exc_data:
        criar_reserva(
            db_session,
            id_cliente=cliente.id_cliente,
            id_quarto=quarto.id_quarto,
            data_entrada=d1,
            data_saida=d1,
            n_hospedes=1,
        )
    assert exc_data.value.status_code == 400

    with pytest.raises(HTTPException) as exc_cap:
        criar_reserva(
            db_session,
            id_cliente=cliente.id_cliente,
            id_quarto=quarto.id_quarto,
            data_entrada=d1,
            data_saida=d1 + timedelta(days=2),
            n_hospedes=5,
        )
    assert exc_cap.value.status_code == 400


def test_rn103_e_rn104_checkin_checkout_e_evento(db_session: Session) -> None:
    """RN1.03 e RN1.04: check-in exige quarto livre e data <= hoje; check-out -> por_limpar + evento."""
    quarto = db_session.scalar(select(Quarto).where(Quarto.estado == "livre").limit(1))
    cliente = db_session.scalar(select(Cliente).limit(1))
    assert quarto is not None and cliente is not None

    hoje = date.today()
    # Reserva futura não pode fazer check-in hoje
    res_futura = criar_reserva(
        db_session,
        id_cliente=cliente.id_cliente,
        id_quarto=quarto.id_quarto,
        data_entrada=hoje + timedelta(days=5),
        data_saida=hoje + timedelta(days=7),
        n_hospedes=1,
        estado="confirmada",
    )
    with pytest.raises(HTTPException) as exc_fut:
        realizar_checkin(db_session, id_funcionario=2, id_reserva=res_futura.id_reserva, hoje=hoje)
    assert exc_fut.value.status_code == 400

    # Walk-in hoje funciona e passa o quarto a ocupado
    hosp = realizar_checkin(
        db_session,
        id_funcionario=2,
        id_cliente=cliente.id_cliente,
        id_quarto=quarto.id_quarto,
        data_saida_prevista=hoje + timedelta(days=2),
        n_hospedes=1,
        hoje=hoje,
    )
    db_session.refresh(quarto)
    assert quarto.estado == "ocupado"
    assert hosp.estado == "activa"

    # Check-out passa quarto a por_limpar e emite hospedagem.checkout
    hosp_enc = realizar_checkout(db_session, id_hospedagem=hosp.id_hospedagem, id_funcionario=2)
    db_session.refresh(quarto)
    assert quarto.estado == "por_limpar"
    assert hosp_enc.estado == "encerrada"

    evento = db_session.scalar(
        select(EventoIntegracao)
        .where(EventoIntegracao.tipo == "hospedagem.checkout")
        .order_by(EventoIntegracao.id_evento.desc())
        .limit(1)
    )
    assert evento is not None
    assert str(hosp.id_hospedagem) in evento.payload_json


def test_rn105_cancelamento_menos_24h_retencao_sinal(db_session: Session) -> None:
    """RN1.05: cancelamento com < 24h retém o sinal; com >= 24h não retém."""
    quartos = list(db_session.scalars(select(Quarto).where(Quarto.estado == "livre").limit(2)).all())
    cliente = db_session.scalar(select(Cliente).limit(1))
    assert len(quartos) == 2 and cliente is not None

    hoje = date.today()
    # Caso 1: falta 10h para o check-in (14:00)
    r1 = criar_reserva(
        db_session,
        id_cliente=cliente.id_cliente,
        id_quarto=quartos[0].id_quarto,
        data_entrada=hoje + timedelta(days=1),
        data_saida=hoje + timedelta(days=3),
        n_hospedes=1,
    )
    db_session.add(
        Pagamento(id_reserva=r1.id_reserva, valor=30000, metodo="tpa", tipo="sinal", id_funcionario=2)
    )
    db_session.commit()

    agora_curto = datetime.combine(hoje + timedelta(days=1), datetime.min.time(), tzinfo=timezone.utc) + timedelta(hours=4)
    _, retido, menos_24h, _ = cancelar_reserva(db_session, r1.id_reserva, 2, agora=agora_curto)
    assert menos_24h is True
    assert retido == 30000

    # Caso 2: faltam 72h
    r2 = criar_reserva(
        db_session,
        id_cliente=cliente.id_cliente,
        id_quarto=quartos[1].id_quarto,
        data_entrada=hoje + timedelta(days=4),
        data_saida=hoje + timedelta(days=6),
        n_hospedes=1,
    )
    db_session.add(
        Pagamento(id_reserva=r2.id_reserva, valor=25000, metodo="tpa", tipo="sinal", id_funcionario=2)
    )
    db_session.commit()

    agora_longo = datetime.combine(hoje + timedelta(days=1), datetime.min.time(), tzinfo=timezone.utc)
    _, retido2, menos_24h2, _ = cancelar_reserva(db_session, r2.id_reserva, 2, agora=agora_longo)
    assert menos_24h2 is False
    assert retido2 == 0


def test_calculo_tarifa_por_epoca(db_session: Session) -> None:
    """Soma correctamente noites em época baixa e época alta."""
    tipo = db_session.scalar(select(TipoQuarto).where(TipoQuarto.designacao == "Standard Suite King"))
    assert tipo is not None
    ano = date.today().year
    # 31 de Maio (baixa: 75 000) + 1 de Junho (alta: 98 000) = 173 000
    total = calcular_valor_reserva(db_session, tipo.id_tipo, date(ano, 5, 31), date(ano, 6, 2))
    assert total == 75000 + 98000


def test_auth_permissoes_e_integracao_api(client: TestClient, db_session: Session) -> None:
    """Testa autenticação, restrição de perfil, endpoints de integração e reserva pública."""
    # 1. Login recepção e acesso M1
    headers_rec = _login_headers(client, "recepcao", "Recepcao123!")
    resp_painel = client.get("/api/reservas/painel", headers=headers_rec)
    assert resp_painel.status_code == 200

    # 2. Recepcionista não pode editar tarifas (só gestor/admin)
    tarifa = db_session.scalar(select(Tarifa).limit(1))
    assert tarifa is not None
    resp_tarifa = client.put(
        f"/api/reservas/tarifas/{tarifa.id_tarifa}",
        json={"preco_noite": 99000},
        headers=headers_rec,
    )
    assert resp_tarifa.status_code == 403

    # 3. Governanta (M3) pode alterar estado do quarto via endpoint de integração
    headers_gov = _login_headers(client, "governanta", "Governanta123!")
    quarto_sujo = db_session.scalar(select(Quarto).where(Quarto.estado == "por_limpar").limit(1))
    assert quarto_sujo is not None
    resp_patch = client.patch(
        f"/api/reservas/integracao/quartos/{quarto_sujo.id_quarto}/estado",
        json={"estado": "livre"},
        headers=headers_gov,
    )
    assert resp_patch.status_code == 200
    assert resp_patch.json()["estado"] == "livre"

    # 4. Reserva pública cria reserva pendente e permite consulta
    tipo = db_session.scalar(select(TipoQuarto).limit(1))
    assert tipo is not None
    d_in = (date.today() + timedelta(days=40)).isoformat()
    d_out = (date.today() + timedelta(days=42)).isoformat()
    resp_pub = client.post(
        "/api/public/reservas",
        json={
            "id_tipo": tipo.id_tipo,
            "data_entrada": d_in,
            "data_saida": d_out,
            "n_hospedes": 1,
            "nome": "Carlos Alberto Teste",
            "bi_passaporte": "009988776LA099",
            "nacionalidade": "Angolana",
            "telefone": "+244 923 999 888",
            "email": "carlos.teste@exemplo.ao",
        },
    )
    assert resp_pub.status_code == 201, resp_pub.text
    codigo = resp_pub.json()["codigo"]
    assert codigo.startswith("PSH-")
    assert resp_pub.json()["estado"] == "pendente"

    resp_cons = client.get(
        "/api/public/reservas/consultar",
        params={"codigo": codigo, "verificacao": "Teste"},
    )
    assert resp_cons.status_code == 200
    assert resp_cons.json()["codigo"] == codigo
