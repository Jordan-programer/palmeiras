"""Modelos partilhados de autenticação e autorização (alinhados com M4)."""

from datetime import datetime
from sqlalchemy import Boolean, DateTime, ForeignKey, Integer, String
from sqlalchemy.orm import Mapped, mapped_column, relationship

from app.core.db import Base


# ==============================================================================
# SUBSTITUIR PELA TABELA DO M4 (Recursos Humanos e Financeiro)
# Stub mínimo criado apenas para satisfazer as chaves estrangeiras id_funcionario
# nos módulos M1, M2, M3 e na tabela utilizador.
# ==============================================================================
class Funcionario(Base):
    """Stub mínimo de funcionário (SUBSTITUIR PELA TABELA DO M4)."""

    __tablename__ = "funcionario"

    id_funcionario: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    nome: Mapped[str] = mapped_column(String(150), nullable=False)
    email: Mapped[str] = mapped_column(String(150), unique=True, nullable=False)
    estado: Mapped[str] = mapped_column(String(30), default="activo", nullable=False)


class Perfil(Base):
    """Perfis de acesso partilhados entre os 4 módulos."""

    __tablename__ = "perfil"

    id_perfil: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    nome: Mapped[str] = mapped_column(String(50), unique=True, nullable=False)
    modulo_acesso: Mapped[str] = mapped_column(String(50), nullable=False)

    utilizadores: Mapped[list["Utilizador"]] = relationship("Utilizador", back_populates="perfil")


class Utilizador(Base):
    """Contas de acesso interno ao HotelGest."""

    __tablename__ = "utilizador"

    id_utilizador: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    id_funcionario: Mapped[int | None] = mapped_column(
        Integer, ForeignKey("funcionario.id_funcionario"), nullable=True
    )
    username: Mapped[str] = mapped_column(String(60), unique=True, nullable=False, index=True)
    password_hash: Mapped[str] = mapped_column(String(255), nullable=False)
    id_perfil: Mapped[int] = mapped_column(
        Integer, ForeignKey("perfil.id_perfil"), nullable=False
    )
    activo: Mapped[bool] = mapped_column(Boolean, default=True, nullable=False)
    ultimo_login: Mapped[datetime | None] = mapped_column(DateTime(timezone=True), nullable=True)

    perfil: Mapped[Perfil] = relationship("Perfil", back_populates="utilizadores", lazy="joined")
    funcionario: Mapped[Funcionario | None] = relationship("Funcionario", lazy="joined")
