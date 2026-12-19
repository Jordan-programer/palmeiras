"""Configuração da base de dados SQLite com SQLAlchemy 2.x e PRAGMA foreign_keys=ON."""

from collections.abc import Generator
from sqlalchemy import create_engine, event
from sqlalchemy.engine import Engine
from sqlalchemy.orm import DeclarativeBase, Session, sessionmaker

from app.core.config import get_settings

settings = get_settings()

connect_args = {"check_same_thread": False} if settings.DATABASE_URL.startswith("sqlite") else {}
engine = create_engine(
    settings.DATABASE_URL,
    connect_args=connect_args,
    future=True,
)


@event.listens_for(Engine, "connect")
def _set_sqlite_pragma(dbapi_connection, _connection_record) -> None:
    """Garante integridade referencial em todas as ligações SQLite."""
    if settings.DATABASE_URL.startswith("sqlite"):
        cursor = dbapi_connection.cursor()
        cursor.execute("PRAGMA foreign_keys=ON")
        cursor.close()


SessionLocal = sessionmaker(bind=engine, autoflush=False, autocommit=False, expire_on_commit=False)


class Base(DeclarativeBase):
    """Classe base para todos os modelos ORM dos módulos."""
    pass


def get_db() -> Generator[Session, None, None]:
    """Dependência FastAPI que fornece uma sessão de base de dados por pedido."""
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()
