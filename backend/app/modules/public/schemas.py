"""Schemas Pydantic v2 para os endpoints públicos do site."""

from datetime import date, datetime
from pydantic import BaseModel, EmailStr, Field


class PublicTipoQuartoOut(BaseModel):
    id_tipo: int
    designacao: str
    descricao: str
    capacidade: int
    comodidades: list[str]
    imagem: str
    preco_atual: int
    preco_baixa: int
    preco_alta: int


class PublicDisponibilidadeItem(BaseModel):
    id_tipo: int
    designacao: str
    descricao: str
    capacidade: int
    comodidades: list[str]
    imagem: str
    quartos_disponiveis: int
    noites: int
    valor_total: int


class PublicReservaCreate(BaseModel):
    id_tipo: int
    data_entrada: date
    data_saida: date
    n_hospedes: int = Field(..., ge=1, le=10)
    nome: str = Field(..., min_length=2, max_length=150)
    bi_passaporte: str = Field(..., min_length=4, max_length=60)
    nacionalidade: str = Field(..., min_length=2, max_length=80)
    telefone: str = Field(..., min_length=6, max_length=40)
    email: EmailStr


class PublicReservaOut(BaseModel):
    codigo: str
    estado: str
    tipo_designacao: str
    quarto_numero: str
    data_entrada: date
    data_saida: date
    n_hospedes: int
    valor_total: int
    cliente_nome: str
    data_criacao: datetime


class NewsletterCreate(BaseModel):
    email: EmailStr
    consentimento: bool


class ContactoCreate(BaseModel):
    nome: str = Field(..., min_length=2, max_length=150)
    email: EmailStr
    assunto: str = Field(..., min_length=2, max_length=200)
    mensagem: str = Field(..., min_length=5, max_length=3000)
