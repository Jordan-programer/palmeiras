"""Dependências FastAPI partilhadas para autenticação e controlo de acesso por perfil."""

from collections.abc import Callable
from dataclasses import dataclass

import jwt
from fastapi import Depends, HTTPException, status
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from sqlalchemy.orm import Session

from app.core.db import get_db
from app.core.security import decode_access_token
from app.shared.auth.models import Utilizador

_bearer_scheme = HTTPBearer(auto_error=False)


@dataclass(frozen=True)
class CurrentUser:
    """Representação do utilizador autenticado extraída do JWT e validada na BD."""

    id_utilizador: int
    id_funcionario: int | None
    username: str
    perfil: str
    modulo_acesso: str


def get_current_user(
    credentials: HTTPAuthorizationCredentials | None = Depends(_bearer_scheme),
    db: Session = Depends(get_db),
) -> CurrentUser:
    """Valida o JWT Bearer e devolve o utilizador activo."""
    if credentials is None or not credentials.credentials:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Autenticação necessária.",
        )

    try:
        payload = decode_access_token(credentials.credentials)
        user_id = int(payload["id_utilizador"])
    except (jwt.PyJWTError, KeyError, ValueError):
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Sessão inválida ou expirada.",
        )

    user = db.get(Utilizador, user_id)
    if user is None or not user.activo:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Utilizador inactivo ou inexistente.",
        )

    return CurrentUser(
        id_utilizador=user.id_utilizador,
        id_funcionario=user.id_funcionario,
        username=user.username,
        perfil=user.perfil.nome,
        modulo_acesso=user.perfil.modulo_acesso,
    )


def require_perfil(*perfis_permitidos: str) -> Callable[[CurrentUser], CurrentUser]:
    """Dependência reutilizável por todos os módulos para restringir acesso por perfil."""

    def _checker(user: CurrentUser = Depends(get_current_user)) -> CurrentUser:
        if user.perfil not in perfis_permitidos:
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="Sem permissão para aceder a este recurso.",
            )
        return user

    return _checker
