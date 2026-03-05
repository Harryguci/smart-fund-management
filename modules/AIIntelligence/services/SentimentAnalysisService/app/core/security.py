"""Authentication and authorization helpers for the SentimentAnalysisService."""

from __future__ import annotations

from typing import List, Optional

from fastapi import Depends, HTTPException, status
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from jose import JWTError, jwt
from pydantic import BaseModel

from app.core.config import settings

_security_scheme = HTTPBearer(auto_error=False)


class UserContext(BaseModel):
    """Lightweight representation of the authenticated user."""

    sub: str
    roles: List[str] = []
    name: Optional[str] = None


async def get_current_user(
    credentials: HTTPAuthorizationCredentials | None = Depends(_security_scheme),
) -> UserContext:
    """
    Extract user information from the bearer token.

    The ApiGateway is responsible for validating the JWT signature and lifetime.
    Here we decode claims without re-validating the signature and enforce presence
    of basic identity information plus roles.
    """
    if credentials is None or credentials.scheme.lower() != "bearer":
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Not authenticated",
        )

    token = credentials.credentials

    try:
        # Trust that the gateway has already validated the token.
        # Decode claims without verifying the signature again.
        claims = jwt.get_unverified_claims(token)
    except JWTError:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Invalid access token",
        )

    subject = (
        claims.get("sub")
        or claims.get("user_id")
        or claims.get("client_id")
        or claims.get("uid")
    )
    if not subject:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Invalid access token: missing subject",
        )

    raw_roles = (
        claims.get("roles")
        or claims.get("role")
        or claims.get(
            "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
        )
    )

    roles: List[str]
    if isinstance(raw_roles, list):
        roles = [str(r) for r in raw_roles]
    elif isinstance(raw_roles, str):
        roles = [r.strip() for r in raw_roles.split(" ") if r.strip()]
    else:
        roles = []

    return UserContext(
        sub=str(subject),
        roles=roles,
        name=claims.get("name")
        or claims.get("preferred_username")
        or claims.get("unique_name"),
    )


_FINANCE_ADMIN_ROLES = {"FinanceSpecialist", "Backoffice", "Admin"}


async def require_finance_admin(user: UserContext = Depends(get_current_user)) -> UserContext:
    """
    Ensure the current user has a finance-admin style role.

    This matches the FinanceSpecialist / Backoffice roles used on the .NET side.
    """
    if not any(role in _FINANCE_ADMIN_ROLES for role in user.roles):
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="Insufficient permissions for finance admin operations",
        )

    return user

