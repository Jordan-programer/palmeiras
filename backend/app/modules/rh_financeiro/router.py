"""Router de exemplo do Módulo 4: Recursos Humanos e Financeiro (a implementar pelo grupo)."""

from fastapi import APIRouter, Depends
from app.core.dependencies import require_perfil

router = APIRouter(prefix="/api/rh-financeiro", tags=["M4 - RH e Financeiro (Stub)"])


@router.get(
    "/status",
    dependencies=[Depends(require_perfil("gestor_rh", "contabilista", "administrador"))],
)
def status_modulo() -> dict[str, str]:
    return {
        "modulo": "M4 - Recursos Humanos e Financeiro",
        "estado": "em_desenvolvimento",
        "mensagem": "Módulo em desenvolvimento por outro membro do grupo.",
    }
