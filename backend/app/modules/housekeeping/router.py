"""Router de exemplo do Módulo 3: Housekeeping e Manutenção (a implementar pelo grupo)."""

from fastapi import APIRouter, Depends
from app.core.dependencies import require_perfil

router = APIRouter(prefix="/api/housekeeping", tags=["M3 - Housekeeping e Manutenção (Stub)"])


@router.get(
    "/status",
    dependencies=[
        Depends(require_perfil("governanta", "limpeza", "tecnico_manutencao", "administrador"))
    ],
)
def status_modulo() -> dict[str, str]:
    return {
        "modulo": "M3 - Housekeeping e Manutenção",
        "estado": "em_desenvolvimento",
        "mensagem": "Módulo em desenvolvimento por outro membro do grupo.",
    }
