"""Aplicação principal FastAPI do Sistema HotelGest — Palmeiras Suite Hotel."""

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from app.core.config import get_settings
from app.core.db import Base, engine
from app.shared.auth.router import router as auth_router
from app.modules.public.router import router as public_router
from app.modules.reservas.router import router as reservas_router
from app.modules.restaurante.router import router as restaurante_router
from app.modules.housekeeping.router import router as housekeeping_router
from app.modules.rh_financeiro.router import router as rh_financeiro_router

# Garante o registo de todos os modelos no metadata do SQLAlchemy
from app.core import events as _core_events  # noqa: F401
from app.shared.auth import models as _auth_models  # noqa: F401
from app.modules.public import models as _public_models  # noqa: F401
from app.modules.reservas import models as _reservas_models  # noqa: F401

settings = get_settings()

app = FastAPI(
    title="HotelGest — Palmeiras Suite Hotel",
    description=(
        "API modular do Sistema HotelGest (UNIA, Programação WEB). "
        "Inclui Autenticação Comum, Site Público e Módulo 1 (Reservas e Recepção)."
    ),
    version="1.0.0",
)

app.add_middleware(
    CORSMiddleware,
    allow_origins=settings.cors_origins_list,
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Registo dos routers por módulo (/api/<modulo>)
app.include_router(auth_router)
app.include_router(public_router)
app.include_router(reservas_router)
app.include_router(restaurante_router)
app.include_router(housekeeping_router)
app.include_router(rh_financeiro_router)


@app.on_event("startup")
def on_startup() -> None:
    """Cria tabelas caso não existam (para desenvolvimento rápido; em produção usar Alembic)."""
    Base.metadata.create_all(bind=engine)


@app.get("/api/health", tags=["Sistema"])
def health_check() -> dict[str, str]:
    return {"status": "ok", "sistema": "HotelGest"}
