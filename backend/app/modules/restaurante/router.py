"""Router de exemplo do Módulo 2: Restaurante e Serviços (a implementar pelo grupo)."""

from fastapi import APIRouter, Depends
from app.core.dependencies import require_perfil

router = APIRouter(prefix="/api/restaurante", tags=["M2 - Restaurante e Serviços (Stub)"])


@router.get(
    "/status",
    dependencies=[Depends(require_perfil("empregado_mesa", "cozinha", "administrador"))],
)
def status_modulo() -> dict[str, str]:
    return {
        "modulo": "M2 - Restaurante e Serviços",
        "estado": "em_desenvolvimento",
        "mensagem": "Módulo em desenvolvimento por outro membro do grupo.",
    }
