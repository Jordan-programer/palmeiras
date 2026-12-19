"""Mapa único de redirecionamento por perfil (espelhado em frontend/src/shared/auth/rotas.ts)."""

ROTAS_POR_PERFIL: dict[str, str] = {
    "administrador": "/admin",
    "recepcionista": "/reservas",
    "gestor": "/reservas",
    "empregado_mesa": "/restaurante",
    "cozinha": "/restaurante",
    "governanta": "/housekeeping",
    "limpeza": "/housekeeping",
    "tecnico_manutencao": "/housekeeping",
    "gestor_rh": "/rh-financeiro",
    "contabilista": "/rh-financeiro",
}


def obter_rota_inicial(perfil: str) -> str:
    return ROTAS_POR_PERFIL.get(perfil, "/login")
