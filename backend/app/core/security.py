"""Segurança: hash de palavras-passe (Argon2), tokens JWT (PyJWT) e controlo de tentativas de login."""

from datetime import datetime, timedelta, timezone
from typing import Any

import jwt
from argon2 import PasswordHasher
from argon2.exceptions import VerifyMismatchError

from app.core.config import get_settings

settings = get_settings()
_ph = PasswordHasher()

# Registo em memória de tentativas falhadas por username: {username: (count, blocked_until)}
_failed_attempts: dict[str, tuple[int, datetime | None]] = {}


def hash_password(password: str) -> str:
    """Gera hash Argon2 seguro para a palavra-passe."""
    return _ph.hash(password)


def verify_password(plain_password: str, password_hash: str) -> bool:
    """Verifica a palavra-passe contra o hash Argon2 armazenado."""
    try:
        return _ph.verify(password_hash, plain_password)
    except VerifyMismatchError:
        return False


def create_access_token(data: dict[str, Any], expires_minutes: int | None = None) -> str:
    """Cria um token JWT assinado com tempo de expiração."""
    to_encode = data.copy()
    expire = datetime.now(timezone.utc) + timedelta(
        minutes=expires_minutes or settings.JWT_EXPIRE_MINUTES
    )
    to_encode["exp"] = expire
    return jwt.encode(to_encode, settings.JWT_SECRET, algorithm=settings.JWT_ALGORITHM)


def decode_access_token(token: str) -> dict[str, Any]:
    """Descodifica e valida o token JWT; lança jwt.PyJWTError se inválido ou expirado."""
    return jwt.decode(token, settings.JWT_SECRET, algorithms=[settings.JWT_ALGORITHM])


def check_login_blocked(username: str) -> int | None:
    """Devolve segundos restantes de bloqueio se o utilizador estiver bloqueado, ou None."""
    entry = _failed_attempts.get(username)
    if not entry:
        return None
    count, blocked_until = entry
    if blocked_until is None:
        return None
    now = datetime.now(timezone.utc)
    if now >= blocked_until:
        _failed_attempts.pop(username, None)
        return None
    return max(1, int((blocked_until - now).total_seconds()))


def register_failed_login(username: str) -> int | None:
    """Regista tentativa falhada; devolve segundos de bloqueio se atingir o limite."""
    count, blocked_until = _failed_attempts.get(username, (0, None))
    count += 1
    if count >= settings.MAX_TENTATIVAS_LOGIN:
        blocked_until = datetime.now(timezone.utc) + timedelta(
            minutes=settings.BLOQUEIO_LOGIN_MINUTOS
        )
        _failed_attempts[username] = (count, blocked_until)
        return settings.BLOQUEIO_LOGIN_MINUTOS * 60
    _failed_attempts[username] = (count, None)
    return None


def reset_login_attempts(username: str) -> None:
    """Limpa o contador de tentativas falhadas após login bem-sucedido."""
    _failed_attempts.pop(username, None)
