"""Modelos ORM do Módulo 1: Reservas e Recepção (nomes exactos da especificação)."""

from datetime import date, datetime, timezone
from sqlalchemy import Date, DateTime, ForeignKey, Index, Integer, String, Text
from sqlalchemy.orm import Mapped, mapped_column, relationship

from app.core.db import Base


class Cliente(Base):
    __tablename__ = "cliente"

    id_cliente: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    nome: Mapped[str] = mapped_column(String(150), nullable=False)
    bi_passaporte: Mapped[str] = mapped_column(String(60), unique=True, nullable=False, index=True)
    nacionalidade: Mapped[str] = mapped_column(String(80), nullable=False)
    telefone: Mapped[str] = mapped_column(String(40), nullable=False)
    email: Mapped[str] = mapped_column(String(150), nullable=False)
    data_registo: Mapped[datetime] = mapped_column(
        DateTime(timezone=True), default=lambda: datetime.now(timezone.utc), nullable=False
    )

    reservas: Mapped[list["Reserva"]] = relationship("Reserva", back_populates="cliente")
    hospedagens: Mapped[list["Hospedagem"]] = relationship("Hospedagem", back_populates="cliente")


class TipoQuarto(Base):
    __tablename__ = "tipo_quarto"

    id_tipo: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    designacao: Mapped[str] = mapped_column(String(100), unique=True, nullable=False)
    descricao: Mapped[str] = mapped_column(Text, nullable=False)
    capacidade: Mapped[int] = mapped_column(Integer, nullable=False)
    comodidades: Mapped[str] = mapped_column(Text, nullable=False)  # lista separada por vírgulas ou JSON
    imagem: Mapped[str] = mapped_column(String(255), nullable=False)

    tarifas: Mapped[list["Tarifa"]] = relationship("Tarifa", back_populates="tipo_quarto")
    quartos: Mapped[list["Quarto"]] = relationship("Quarto", back_populates="tipo_quarto")


class Tarifa(Base):
    __tablename__ = "tarifa"

    id_tarifa: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    id_tipo: Mapped[int] = mapped_column(
        Integer, ForeignKey("tipo_quarto.id_tipo"), nullable=False
    )
    preco_noite: Mapped[int] = mapped_column(Integer, nullable=False)  # em Kwanzas (inteiro)
    data_inicio: Mapped[date] = mapped_column(Date, nullable=False)
    data_fim: Mapped[date] = mapped_column(Date, nullable=False)
    epoca: Mapped[str] = mapped_column(String(30), nullable=False)  # baixa | alta

    tipo_quarto: Mapped[TipoQuarto] = relationship("TipoQuarto", back_populates="tarifas")


class Quarto(Base):
    __tablename__ = "quarto"

    id_quarto: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    numero: Mapped[str] = mapped_column(String(20), unique=True, nullable=False)
    andar: Mapped[int] = mapped_column(Integer, nullable=False)
    id_tipo: Mapped[int] = mapped_column(
        Integer, ForeignKey("tipo_quarto.id_tipo"), nullable=False
    )
    estado: Mapped[str] = mapped_column(
        String(20), default="livre", nullable=False, index=True
    )  # livre | ocupado | por_limpar | manutencao

    tipo_quarto: Mapped[TipoQuarto] = relationship(
        "TipoQuarto", back_populates="quartos", lazy="joined"
    )
    reservas: Mapped[list["Reserva"]] = relationship("Reserva", back_populates="quarto")
    hospedagens: Mapped[list["Hospedagem"]] = relationship("Hospedagem", back_populates="quarto")


class Reserva(Base):
    __tablename__ = "reserva"
    __table_args__ = (
        Index("ix_reserva_quarto_datas", "id_quarto", "data_entrada", "data_saida"),
        Index("ix_reserva_estado", "estado"),
    )

    id_reserva: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    codigo: Mapped[str] = mapped_column(String(20), unique=True, nullable=False, index=True)
    id_cliente: Mapped[int] = mapped_column(
        Integer, ForeignKey("cliente.id_cliente"), nullable=False
    )
    id_quarto: Mapped[int] = mapped_column(
        Integer, ForeignKey("quarto.id_quarto"), nullable=False
    )
    data_entrada: Mapped[date] = mapped_column(Date, nullable=False)
    data_saida: Mapped[date] = mapped_column(Date, nullable=False)
    n_hospedes: Mapped[int] = mapped_column(Integer, nullable=False)
    estado: Mapped[str] = mapped_column(
        String(20), default="pendente", nullable=False
    )  # pendente | confirmada | cancelada | em_curso | concluida | no_show
    valor_total: Mapped[int] = mapped_column(Integer, nullable=False)  # em Kwanzas (inteiro)
    data_criacao: Mapped[datetime] = mapped_column(
        DateTime(timezone=True), default=lambda: datetime.now(timezone.utc), nullable=False
    )
    # FK para stub funcionario (SUBSTITUIR PELA TABELA DO M4)
    id_funcionario: Mapped[int | None] = mapped_column(
        Integer, ForeignKey("funcionario.id_funcionario"), nullable=True
    )

    cliente: Mapped[Cliente] = relationship("Cliente", back_populates="reservas", lazy="joined")
    quarto: Mapped[Quarto] = relationship("Quarto", back_populates="reservas", lazy="joined")
    pagamentos: Mapped[list["Pagamento"]] = relationship("Pagamento", back_populates="reserva")


class Hospedagem(Base):
    __tablename__ = "hospedagem"
    __table_args__ = (Index("ix_hospedagem_estado", "estado"),)

    id_hospedagem: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    id_reserva: Mapped[int | None] = mapped_column(
        Integer, ForeignKey("reserva.id_reserva"), nullable=True
    )
    id_cliente: Mapped[int] = mapped_column(
        Integer, ForeignKey("cliente.id_cliente"), nullable=False
    )
    id_quarto: Mapped[int] = mapped_column(
        Integer, ForeignKey("quarto.id_quarto"), nullable=False
    )
    data_checkin: Mapped[datetime] = mapped_column(DateTime(timezone=True), nullable=False)
    data_checkout: Mapped[datetime | None] = mapped_column(DateTime(timezone=True), nullable=True)
    estado: Mapped[str] = mapped_column(
        String(20), default="activa", nullable=False
    )  # activa | encerrada
    # FK para stub funcionario (SUBSTITUIR PELA TABELA DO M4)
    id_funcionario: Mapped[int] = mapped_column(
        Integer, ForeignKey("funcionario.id_funcionario"), nullable=False
    )

    cliente: Mapped[Cliente] = relationship("Cliente", back_populates="hospedagens", lazy="joined")
    quarto: Mapped[Quarto] = relationship("Quarto", back_populates="hospedagens", lazy="joined")
    reserva: Mapped[Reserva | None] = relationship("Reserva", lazy="joined")
    pagamentos: Mapped[list["Pagamento"]] = relationship("Pagamento", back_populates="hospedagem")


class Pagamento(Base):
    __tablename__ = "pagamento"

    id_pagamento: Mapped[int] = mapped_column(Integer, primary_key=True, autoincrement=True)
    id_reserva: Mapped[int | None] = mapped_column(
        Integer, ForeignKey("reserva.id_reserva"), nullable=True
    )
    id_hospedagem: Mapped[int | None] = mapped_column(
        Integer, ForeignKey("hospedagem.id_hospedagem"), nullable=True
    )
    valor: Mapped[int] = mapped_column(Integer, nullable=False)  # em Kwanzas (inteiro)
    metodo: Mapped[str] = mapped_column(
        String(20), nullable=False
    )  # numerario | tpa | transferencia
    tipo: Mapped[str] = mapped_column(String(20), nullable=False)  # sinal | final
    data_pagamento: Mapped[datetime] = mapped_column(
        DateTime(timezone=True), default=lambda: datetime.now(timezone.utc), nullable=False
    )
    # FK para stub funcionario (SUBSTITUIR PELA TABELA DO M4)
    id_funcionario: Mapped[int] = mapped_column(
        Integer, ForeignKey("funcionario.id_funcionario"), nullable=False
    )

    reserva: Mapped[Reserva | None] = relationship("Reserva", back_populates="pagamentos")
    hospedagem: Mapped[Hospedagem | None] = relationship("Hospedagem", back_populates="pagamentos")
