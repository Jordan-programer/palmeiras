"""Schemas Pydantic v2 do Módulo 1: Reservas e Recepção."""

from datetime import date, datetime
from typing import Literal
from pydantic import BaseModel, ConfigDict, EmailStr, Field


EstadoQuarto = Literal["livre", "ocupado", "por_limpar", "manutencao"]
EstadoReserva = Literal["pendente", "confirmada", "cancelada", "em_curso", "concluida", "no_show"]
MetodoPagamento = Literal["numerario", "tpa", "transferencia"]
TipoPagamento = Literal["sinal", "final"]


class ClienteBase(BaseModel):
    nome: str = Field(..., min_length=2, max_length=150)
    bi_passaporte: str = Field(..., min_length=4, max_length=60)
    nacionalidade: str = Field(..., min_length=2, max_length=80)
    telefone: str = Field(..., min_length=6, max_length=40)
    email: EmailStr


class ClienteCreate(ClienteBase):
    pass


class ClienteUpdate(BaseModel):
    nome: str | None = Field(default=None, min_length=2, max_length=150)
    nacionalidade: str | None = Field(default=None, min_length=2, max_length=80)
    telefone: str | None = Field(default=None, min_length=6, max_length=40)
    email: EmailStr | None = None


class ClienteOut(ClienteBase):
    model_config = ConfigDict(from_attributes=True)

    id_cliente: int
    data_registo: datetime


class TarifaBase(BaseModel):
    id_tipo: int
    preco_noite: int = Field(..., gt=0)
    data_inicio: date
    data_fim: date
    epoca: Literal["baixa", "alta"]


class TarifaCreate(TarifaBase):
    pass


class TarifaUpdate(BaseModel):
    preco_noite: int | None = Field(default=None, gt=0)
    data_inicio: date | None = None
    data_fim: date | None = None
    epoca: Literal["baixa", "alta"] | None = None


class TarifaOut(TarifaBase):
    model_config = ConfigDict(from_attributes=True)

    id_tarifa: int


class TipoQuartoBase(BaseModel):
    designacao: str = Field(..., min_length=2, max_length=100)
    descricao: str = Field(..., min_length=5)
    capacidade: int = Field(..., ge=1, le=10)
    comodidades: str = Field(..., min_length=2)
    imagem: str = Field(..., min_length=2, max_length=255)


class TipoQuartoCreate(TipoQuartoBase):
    pass


class TipoQuartoUpdate(BaseModel):
    designacao: str | None = Field(default=None, min_length=2, max_length=100)
    descricao: str | None = Field(default=None, min_length=5)
    capacidade: int | None = Field(default=None, ge=1, le=10)
    comodidades: str | None = None
    imagem: str | None = None


class TipoQuartoOut(TipoQuartoBase):
    model_config = ConfigDict(from_attributes=True)

    id_tipo: int
    tarifas: list[TarifaOut] = []


class QuartoBase(BaseModel):
    numero: str = Field(..., min_length=1, max_length=20)
    andar: int = Field(..., ge=1, le=30)
    id_tipo: int
    estado: EstadoQuarto = "livre"


class QuartoCreate(QuartoBase):
    pass


class QuartoUpdate(BaseModel):
    numero: str | None = Field(default=None, min_length=1, max_length=20)
    andar: int | None = Field(default=None, ge=1, le=30)
    id_tipo: int | None = None
    estado: EstadoQuarto | None = None


class QuartoEstadoPatch(BaseModel):
    estado: EstadoQuarto


class QuartoOut(QuartoBase):
    model_config = ConfigDict(from_attributes=True)

    id_quarto: int
    tipo_designacao: str | None = None
    capacidade: int | None = None


class ReservaCreate(BaseModel):
    id_cliente: int
    id_quarto: int
    data_entrada: date
    data_saida: date
    n_hospedes: int = Field(..., ge=1, le=10)
    estado: Literal["pendente", "confirmada"] = "confirmada"


class ReservaUpdate(BaseModel):
    id_quarto: int | None = None
    data_entrada: date | None = None
    data_saida: date | None = None
    n_hospedes: int | None = Field(default=None, ge=1, le=10)


class ReservaOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_reserva: int
    codigo: str
    id_cliente: int
    cliente_nome: str | None = None
    cliente_bi: str | None = None
    id_quarto: int
    quarto_numero: str | None = None
    tipo_designacao: str | None = None
    data_entrada: date
    data_saida: date
    n_hospedes: int
    estado: EstadoReserva
    valor_total: int
    data_criacao: datetime
    id_funcionario: int | None = None


class ReservaCancelamentoOut(BaseModel):
    reserva: ReservaOut
    sinal_retido: int
    menos_de_24h: bool
    mensagem: str


class CheckinRequest(BaseModel):
    id_reserva: int | None = None
    # Campos para walk-in (quando id_reserva é None)
    id_cliente: int | None = None
    id_quarto: int | None = None
    data_saida_prevista: date | None = None
    n_hospedes: int | None = Field(default=None, ge=1, le=10)


class HospedagemOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_hospedagem: int
    id_reserva: int | None = None
    reserva_codigo: str | None = None
    id_cliente: int
    cliente_nome: str | None = None
    id_quarto: int
    quarto_numero: str | None = None
    tipo_designacao: str | None = None
    data_checkin: datetime
    data_checkout: datetime | None = None
    estado: Literal["activa", "encerrada"]
    id_funcionario: int


class ConsumoOut(BaseModel):
    descricao: str
    quantidade: int
    valor_unitario: int
    subtotal: int
    data: str


class ContaHospedagemOut(BaseModel):
    id_hospedagem: int
    quarto_numero: str
    cliente_nome: str
    noites: int
    valor_alojamento: int
    consumos: list[ConsumoOut]
    total_consumos: int
    total_ja_pago: int
    total_geral: int
    saldo_a_pagar: int


class CheckoutRequest(BaseModel):
    metodo_pagamento: MetodoPagamento = "tpa"
    valor_pago: int | None = Field(default=None, ge=0)


class PagamentoCreate(BaseModel):
    id_reserva: int | None = None
    id_hospedagem: int | None = None
    valor: int = Field(..., gt=0)
    metodo: MetodoPagamento
    tipo: TipoPagamento


class PagamentoOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_pagamento: int
    id_reserva: int | None = None
    reserva_codigo: str | None = None
    id_hospedagem: int | None = None
    cliente_nome: str | None = None
    valor: int
    metodo: MetodoPagamento
    tipo: TipoPagamento
    data_pagamento: datetime
    id_funcionario: int


class PaginatedResponse(BaseModel):
    items: list
    total: int
    page: int
    page_size: int
