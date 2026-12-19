"""Adaptador de consumos do Módulo 2 (Restaurante e Serviços).

Por defeito devolve lista vazia (stub). Quando INTEGRACAO_M2=true, consulta o endpoint
do M2 para incluir os consumos lançados na conta da hospedagem durante o check-out.
"""

from dataclasses import dataclass
import httpx

from app.core.config import get_settings


@dataclass(frozen=True)
class ConsumoItem:
    descricao: str
    quantidade: int
    valor_unitario: int
    subtotal: int
    data: str


def obter_consumos(id_hospedagem: int) -> list[ConsumoItem]:
    """Devolve a lista de consumos do M2 para a hospedagem indicada."""
    settings = get_settings()
    if not settings.INTEGRACAO_M2:
        return []

    url = f"{settings.M2_BASE_URL.rstrip('/')}/integracao/hospedagens/{id_hospedagem}/consumos"
    try:
        response = httpx.get(url, timeout=5.0)
        response.raise_for_status()
        items = response.json()
        return [
            ConsumoItem(
                descricao=str(item.get("descricao", "Consumo")),
                quantidade=int(item.get("quantidade", 1)),
                valor_unitario=int(item.get("valor_unitario", 0)),
                subtotal=int(item.get("subtotal", 0)),
                data=str(item.get("data", "")),
            )
            for item in items
        ]
    except Exception:
        # Em caso de indisponibilidade do M2, não bloqueia o check-out de emergência
        return []
