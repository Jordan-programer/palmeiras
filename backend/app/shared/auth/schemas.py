"""Schemas Pydantic v2 para autenticação comum."""

from datetime import datetime
from pydantic import BaseModel, ConfigDict, Field


class LoginRequest(BaseModel):
    username: str = Field(..., min_length=2, max_length=60)
    password: str = Field(..., min_length=3, max_length=128)


class UtilizadorInfo(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_utilizador: int
    id_funcionario: int | None
    username: str
    nome_funcionario: str | None = None
    perfil: str
    modulo_acesso: str
    rota_inicial: str
    ultimo_login: datetime | None = None


class LoginResponse(BaseModel):
    access_token: str
    token_type: str = "bearer"
    utilizador: UtilizadorInfo
    rotas_por_perfil: dict[str, str]


class PerfilOut(BaseModel):
    model_config = ConfigDict(from_attributes=True)

    id_perfil: int
    nome: str
    modulo_acesso: str
