"""Script de seed único e idempotente para o Sistema HotelGest (Palmeiras Suite Hotel)."""

from datetime import date, datetime, timedelta, timezone
from sqlalchemy import select
from sqlalchemy.orm import Session

from app.core.db import Base, SessionLocal, engine
from app.core.security import hash_password
from app.shared.auth.models import Funcionario, Perfil, Utilizador
from app.shared.auth.rotas import ROTAS_POR_PERFIL
from app.modules.reservas.models import (
    Cliente,
    Hospedagem,
    Pagamento,
    Quarto,
    Reserva,
    Tarifa,
    TipoQuarto,
)

# ==============================================================================
# DADOS DE SEED CONFIGURÁVEIS (fictícios)
# ==============================================================================
UTILIZADORES_TESTE = [
    ("admin", "Admin123!", "administrador", "admin", "Mateus Baptista", "admin@palmeirassuite.ao"),
    ("recepcao", "Recepcao123!", "recepcionista", "reservas", "Helena Muxima", "recepcao@palmeirassuite.ao"),
    ("gestor", "Gestor123!", "gestor", "reservas", "Carlos Tavares", "gestor@palmeirassuite.ao"),
    ("mesa", "Mesa123!", "empregado_mesa", "restaurante", "Joana Kianda", "mesa@palmeirassuite.ao"),
    ("cozinha", "Cozinha123!", "cozinha", "restaurante", "Pedro Nzuzi", "cozinha@palmeirassuite.ao"),
    ("governanta", "Governanta123!", "governanta", "housekeeping", "Teresa Luemba", "governanta@palmeirassuite.ao"),
    ("limpeza", "Limpeza123!", "limpeza", "housekeeping", "Sofia Kiala", "limpeza@palmeirassuite.ao"),
    ("manutencao", "Manutencao123!", "tecnico_manutencao", "housekeeping", "André Chipenda", "manutencao@palmeirassuite.ao"),
    ("rh", "Rh123!", "gestor_rh", "rh-financeiro", "Beatriz Domingos", "rh@palmeirassuite.ao"),
    ("contabilidade", "Contabilidade123!", "contabilista", "rh-financeiro", "Rui Malanje", "contabilidade@palmeirassuite.ao"),
]

TIPOS_SUITE = [
    {
        "designacao": "Junior Suite",
        "descricao": "Cama king-size mais cama de solteiro, sala de estar, vista para o Atlântico e Talatona; ideal para pequenas famílias.",
        "capacidade": 3,
        "comodidades": "Wi-Fi de alta velocidade, Ar condicionado silencioso, TV 55\", Minibar curado, Cofre digital, Roupão e chinelos",
        "imagem": "/img/junior-suite.jpg",
        "preco_baixa": 85000,
        "preco_alta": 110000,
    },
    {
        "designacao": "Standard Suite King",
        "descricao": "Cama king-size, sala de estar separada, decoração contemporânea; ideal para casais ou viajantes individuais.",
        "capacidade": 2,
        "comodidades": "Wi-Fi de alta velocidade, Ar condicionado, Secretária executiva, Máquina de café expresso, Chuveiro tipo chuva",
        "imagem": "/img/standard-king.jpg",
        "preco_baixa": 75000,
        "preco_alta": 98000,
    },
    {
        "designacao": "Standard Suite Twin",
        "descricao": "Duas camas twin e zona de estar acolhedora; ideal para amigos ou colegas em viagem de negócios.",
        "capacidade": 2,
        "comodidades": "Wi-Fi de alta velocidade, Duas camas twin, Zona de estar, TV 50\", Minibar, Serviço de quartos 24h",
        "imagem": "/img/standard-twin.jpg",
        "preco_baixa": 75000,
        "preco_alta": 98000,
    },
    {
        "designacao": "Deluxe Suite",
        "descricao": "Zonas de estar e de refeições, cama king e camas twin, chuveiro tipo chuva, jacuzzi privativo e varanda.",
        "capacidade": 4,
        "comodidades": "Jacuzzi privativo, Varanda panorâmica, Chuveiro tipo chuva, Sala de refeições, Wi-Fi, Serviço de mordomo",
        "imagem": "/img/deluxe-suite.jpg",
        "preco_baixa": 140000,
        "preco_alta": 180000,
    },
    {
        "designacao": "Executive Suite",
        "descricao": "Cama king, cama twin, zonas de estar e de refeições separadas e vista ampla sobre o litoral de Luanda Sul.",
        "capacidade": 4,
        "comodidades": "Vista ampla para o oceano, Sala de reuniões privada, Máquina de café, Bar privado, Transfer prioritário",
        "imagem": "/img/executive-suite.jpg",
        "preco_baixa": 160000,
        "preco_alta": 205000,
    },
    {
        "designacao": "Premium Suite",
        "descricao": "Planta ampla com camas king e twin, salas separadas, acabamento em madeira tropical e varanda privativa.",
        "capacidade": 5,
        "comodidades": "Varanda privativa ampla, Duas casas de banho completas, Jacuzzi, Sala de jantar, Acesso VIP ao Spa",
        "imagem": "/img/premium-suite.jpg",
        "preco_baixa": 220000,
        "preco_alta": 280000,
    },
]

CLIENTES_SEED = [
    ("Ana Paula Ferreira", "004512890LA041", "Angolana", "+244 923 111 001", "ana.ferreira@exemplo.ao"),
    ("Diogo Manuel Neto", "005891234LA042", "Angolana", "+244 923 111 002", "diogo.neto@exemplo.ao"),
    ("Mariana Costa Silva", "PT99881234", "Portuguesa", "+351 912 345 678", "mariana.silva@exemplo.pt"),
    ("João Pedro Van-Dúnem", "003214567LA039", "Angolana", "+244 924 222 003", "joao.vandunem@exemplo.ao"),
    ("Claire Beaumont", "FR77441122", "Francesa", "+33 6 12 34 56 78", "claire.beaumont@exemplo.fr"),
    ("Nelson Mateus Kambinda", "006712345LA045", "Angolana", "+244 923 333 004", "nelson.kambinda@exemplo.ao"),
    ("Sofia Almeida Rocha", "BR55443322", "Brasileira", "+55 11 98888 7766", "sofia.rocha@exemplo.br"),
    ("Henrique José Lopes", "007123987LA048", "Angolana", "+244 925 444 005", "henrique.lopes@exemplo.ao"),
    ("Amina Diallo", "SN22334455", "Senegalesa", "+221 77 123 45 67", "amina.diallo@exemplo.sn"),
    ("David Mensah", "GH88776655", "Ganesa", "+233 24 123 4567", "david.mensah@exemplo.gh"),
    ("Isabel Cristina Tavares", "008912345LA049", "Angolana", "+244 923 555 006", "isabel.tavares@exemplo.ao"),
    ("Thomas Lindqvist", "SE11229988", "Sueca", "+46 70 123 45 67", "thomas.lindqvist@exemplo.se"),
    ("Lúcia Maria Benguela", "009123456LA050", "Angolana", "+244 923 666 007", "lucia.benguela@exemplo.ao"),
    ("Fernando António Kiala", "002987654LA033", "Angolana", "+244 926 777 008", "fernando.kiala@exemplo.ao"),
    ("Elena Morales", "ES44556677", "Espanhola", "+34 612 345 678", "elena.morales@exemplo.es"),
]


def run_seed(db: Session) -> None:
    """Popula a base de dados caso esteja vazia (idempotente)."""
    if db.scalar(select(Perfil).limit(1)) is not None:
        return

    # 1. Perfis, funcionários stub e utilizadores
    perfis_map: dict[str, Perfil] = {}
    for _, _, perfil_nome, modulo, _, _ in UTILIZADORES_TESTE:
        if perfil_nome not in perfis_map:
            p = Perfil(nome=perfil_nome, modulo_acesso=modulo)
            db.add(p)
            db.flush()
            perfis_map[perfil_nome] = p

    # Garante todos os perfis do mapa mesmo se algum faltar
    for perfil_nome in ROTAS_POR_PERFIL:
        if perfil_nome not in perfis_map:
            p = Perfil(nome=perfil_nome, modulo_acesso="geral")
            db.add(p)
            db.flush()
            perfis_map[perfil_nome] = p

    recepcao_func_id = 1
    for username, password, perfil_nome, _, func_nome, func_email in UTILIZADORES_TESTE:
        func = Funcionario(nome=func_nome, email=func_email, estado="activo")
        db.add(func)
        db.flush()
        if username == "recepcao":
            recepcao_func_id = func.id_funcionario

        user = Utilizador(
            id_funcionario=func.id_funcionario,
            username=username,
            password_hash=hash_password(password),
            id_perfil=perfis_map[perfil_nome].id_perfil,
            activo=True,
        )
        db.add(user)

    # 2. Tipos de quarto e tarifas (época baixa e alta)
    hoje = date.today()
    ano = hoje.year
    tipos_objs: list[TipoQuarto] = []
    for item in TIPOS_SUITE:
        tipo = TipoQuarto(
            designacao=item["designacao"],
            descricao=item["descricao"],
            capacidade=item["capacidade"],
            comodidades=item["comodidades"],
            imagem=item["imagem"],
        )
        db.add(tipo)
        db.flush()
        tipos_objs.append(tipo)

        # Época baixa: Jan–Mai e Set–Nov
        db.add(
            Tarifa(
                id_tipo=tipo.id_tipo,
                preco_noite=item["preco_baixa"],
                data_inicio=date(ano, 1, 1),
                data_fim=date(ano, 5, 31),
                epoca="baixa",
            )
        )
        db.add(
            Tarifa(
                id_tipo=tipo.id_tipo,
                preco_noite=item["preco_baixa"],
                data_inicio=date(ano, 9, 1),
                data_fim=date(ano, 11, 30),
                epoca="baixa",
            )
        )
        # Época alta: Jun–Ago e Dez (e Jan do próximo ano)
        db.add(
            Tarifa(
                id_tipo=tipo.id_tipo,
                preco_noite=item["preco_alta"],
                data_inicio=date(ano, 6, 1),
                data_fim=date(ano, 8, 31),
                epoca="alta",
            )
        )
        db.add(
            Tarifa(
                id_tipo=tipo.id_tipo,
                preco_noite=item["preco_alta"],
                data_inicio=date(ano, 12, 1),
                data_fim=date(ano + 1, 1, 15),
                epoca="alta",
            )
        )

    # 3. 36 Quartos distribuídos por 6 andares (6 quartos por andar)
    quartos_objs: list[Quarto] = []
    distribuicao_tipos = [1, 2, 0, 3, 4, 5]  # Standard King, Standard Twin, Junior, Deluxe, Executive, Premium
    for andar in range(1, 7):
        for pos in range(1, 7):
            numero = f"{andar}{pos:02d}"
            tipo_idx = distribuicao_tipos[(pos - 1) % len(distribuicao_tipos)]
            estado = "livre"
            if andar == 1 and pos == 6:
                estado = "manutencao"
            elif andar == 2 and pos == 5:
                estado = "por_limpar"
            q = Quarto(
                numero=numero,
                andar=andar,
                id_tipo=tipos_objs[tipo_idx].id_tipo,
                estado=estado,
            )
            db.add(q)
            db.flush()
            quartos_objs.append(q)

    # 4. 15 Clientes
    clientes_objs: list[Cliente] = []
    for nome, bi, nac, tel, email in CLIENTES_SEED:
        c = Cliente(
            nome=nome,
            bi_passaporte=bi,
            nacionalidade=nac,
            telefone=tel,
            email=email,
        )
        db.add(c)
        db.flush()
        clientes_objs.append(c)

    # 5. Reservas cobrindo todos os estados: pendente, confirmada, cancelada, em_curso, concluida, no_show
    exemplos = [
        # (idx_cliente, idx_quarto, delta_in, delta_out, n_hospedes, estado, valor)
        (0, 0, 0, 3, 2, "em_curso", 294000),
        (1, 6, -1, 2, 2, "em_curso", 294000),
        (2, 2, 0, 4, 2, "confirmada", 440000),
        (3, 3, 0, 2, 3, "pendente", 360000),
        (4, 4, 2, 5, 2, "confirmada", 615000),
        (5, 5, 3, 6, 4, "pendente", 840000),
        (6, 7, -5, -2, 2, "concluida", 294000),
        (7, 8, -7, -4, 3, "concluida", 330000),
        (8, 9, 4, 7, 2, "cancelada", 540000),
        (9, 10, -2, 0, 2, "no_show", 410000),
        (10, 12, 1, 4, 2, "confirmada", 294000),
        (11, 14, 5, 9, 3, "pendente", 440000),
    ]

    for seq, (c_idx, q_idx, d_in, d_out, hosp, estado, valor) in enumerate(exemplos, start=1):
        quarto = quartos_objs[q_idx]
        res = Reserva(
            codigo=f"PSH-{ano}-{seq:04d}",
            id_cliente=clientes_objs[c_idx].id_cliente,
            id_quarto=quarto.id_quarto,
            data_entrada=hoje + timedelta(days=d_in),
            data_saida=hoje + timedelta(days=d_out),
            n_hospedes=hosp,
            estado=estado,
            valor_total=valor,
            id_funcionario=recepcao_func_id if estado != "pendente" else None,
        )
        db.add(res)
        db.flush()

        if estado == "em_curso":
            quarto.estado = "ocupado"
            hosp_reg = Hospedagem(
                id_reserva=res.id_reserva,
                id_cliente=res.id_cliente,
                id_quarto=res.id_quarto,
                data_checkin=datetime.now(timezone.utc) + timedelta(days=d_in),
                estado="activa",
                id_funcionario=recepcao_func_id,
            )
            db.add(hosp_reg)
            db.flush()
            db.add(
                Pagamento(
                    id_reserva=res.id_reserva,
                    id_hospedagem=hosp_reg.id_hospedagem,
                    valor=int(valor * 0.3),
                    metodo="tpa",
                    tipo="sinal",
                    id_funcionario=recepcao_func_id,
                )
            )
        elif estado == "concluida":
            hosp_reg = Hospedagem(
                id_reserva=res.id_reserva,
                id_cliente=res.id_cliente,
                id_quarto=res.id_quarto,
                data_checkin=datetime.now(timezone.utc) + timedelta(days=d_in),
                data_checkout=datetime.now(timezone.utc) + timedelta(days=d_out),
                estado="encerrada",
                id_funcionario=recepcao_func_id,
            )
            db.add(hosp_reg)
            db.flush()
            db.add(
                Pagamento(
                    id_reserva=res.id_reserva,
                    id_hospedagem=hosp_reg.id_hospedagem,
                    valor=valor,
                    metodo="transferencia",
                    tipo="final",
                    id_funcionario=recepcao_func_id,
                )
            )
        elif estado == "confirmada":
            db.add(
                Pagamento(
                    id_reserva=res.id_reserva,
                    valor=int(valor * 0.3),
                    metodo="transferencia",
                    tipo="sinal",
                    id_funcionario=recepcao_func_id,
                )
            )

    db.commit()


if __name__ == "__main__":
    Base.metadata.create_all(bind=engine)
    with SessionLocal() as session:
        run_seed(session)
    print("Seed concluído com sucesso.")
