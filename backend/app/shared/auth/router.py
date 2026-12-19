"""Router de autenticação comum (/api/auth)."""

from datetime import datetime, timezone

from fastapi import APIRouter, Depends, HTTPException, status
from sqlalchemy import select
from sqlalchemy.orm import Session

from app.core.db import get_db
from app.core.dependencies import CurrentUser, get_current_user, require_perfil
from app.core.security import (
    check_login_blocked,
    create_access_token,
    register_failed_login,
    reset_login_attempts,
    verify_password,
)
from app.shared.auth.models import Perfil, Utilizador
from app.shared.auth.rotas import ROTAS_POR_PERFIL, obter_rota_inicial
from app.shared.auth.schemas import LoginRequest, LoginResponse, PerfilOut, UtilizadorInfo

router = APIRouter(prefix="/api/auth", tags=["Autenticação"])


@router.post("/login", response_model=LoginResponse)
def login(payload: LoginRequest, db: Session = Depends(get_db)) -> LoginResponse:
    """Autentica um utilizador interno e devolve JWT + perfil + rota inicial."""
    username = payload.username.strip().lower()
    blocked_seconds = check_login_blocked(username)
    if blocked_seconds is not None:
        minutos = max(1, (blocked_seconds + 59) // 60)
        raise HTTPException(
            status_code=status.HTTP_429_TOO_MANY_REQUESTS,
            detail=(
                f"Conta temporariamente bloqueada devido a várias tentativas falhadas. "
                f"Tente novamente dentro de {minutos} minuto(s)."
            ),
        )

    user = db.scalar(select(Utilizador).where(Utilizador.username == username))
    if user is None or not verify_password(payload.password, user.password_hash):
        newly_blocked = register_failed_login(username)
        if newly_blocked is not None:
            raise HTTPException(
                status_code=status.HTTP_429_TOO_MANY_REQUESTS,
                detail="Demasiadas tentativas falhadas. Conta bloqueada temporariamente.",
            )
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Nome de utilizador ou palavra-passe incorrectos.",
        )

    if not user.activo:
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="Esta conta encontra-se desactivada. Contacte a administração.",
        )

    reset_login_attempts(username)
    user.ultimo_login = datetime.now(timezone.utc)
    db.commit()
    db.refresh(user)

    token = create_access_token(
        {
            "id_utilizador": user.id_utilizador,
            "username": user.username,
            "perfil": user.perfil.nome,
            "modulo_acesso": user.perfil.modulo_acesso,
        }
    )

    nome_func = user.funcionario.nome if user.funcionario else user.username
    return LoginResponse(
        access_token=token,
        utilizador=UtilizadorInfo(
            id_utilizador=user.id_utilizador,
            id_funcionario=user.id_funcionario,
            username=user.username,
            nome_funcionario=nome_func,
            perfil=user.perfil.nome,
            modulo_acesso=user.perfil.modulo_acesso,
            rota_inicial=obter_rota_inicial(user.perfil.nome),
            ultimo_login=user.ultimo_login,
        ),
        rotas_por_perfil=ROTAS_POR_PERFIL,
    )


@router.get("/me", response_model=UtilizadorInfo)
def me(
    current: CurrentUser = Depends(get_current_user),
    db: Session = Depends(get_db),
) -> UtilizadorInfo:
    """Devolve os dados do utilizador autenticado."""
    user = db.get(Utilizador, current.id_utilizador)
    nome_func = user.funcionario.nome if user and user.funcionario else current.username
    return UtilizadorInfo(
        id_utilizador=current.id_utilizador,
        id_funcionario=current.id_funcionario,
        username=current.username,
        nome_funcionario=nome_func,
        perfil=current.perfil,
        modulo_acesso=current.modulo_acesso,
        rota_inicial=obter_rota_inicial(current.perfil),
        ultimo_login=user.ultimo_login if user else None,
    )


@router.get(
    "/perfis",
    response_model=list[PerfilOut],
    dependencies=[Depends(require_perfil("administrador"))],
)
def listar_perfis(db: Session = Depends(get_db)) -> list[Perfil]:
    """Lista os perfis de acesso existentes (apenas administrador)."""
    return list(db.scalars(select(Perfil).order_by(Perfil.id_perfil)).all())
