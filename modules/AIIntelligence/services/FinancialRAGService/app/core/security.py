"""Authentication and authorization helpers for the FinancialRAGService."""

from __future__ import annotations

from datetime import datetime, timezone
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
    tenant_id: str


async def get_current_user(
    credentials: HTTPAuthorizationCredentials | None = Depends(_security_scheme),
) -> UserContext:
    """
    Extract user information from the bearer token.

    The ApiGateway validates the JWT; here we decode claims without re-validating.
    """
    if credentials is None or credentials.scheme.lower() != "bearer":
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Not authenticated",
        )

    token = credentials.credentials

    try:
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

    exp = claims.get("exp")
    if isinstance(exp, (int, float)):
        expires_at = datetime.fromtimestamp(exp, tz=timezone.utc)
        if expires_at <= datetime.now(tz=timezone.utc):
            raise HTTPException(
                status_code=status.HTTP_401_UNAUTHORIZED,
                detail="Access token expired",
            )

    issuer = claims.get("iss")
    if settings.JWT_EXPECTED_ISSUER and issuer != settings.JWT_EXPECTED_ISSUER:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Invalid token issuer",
        )

    audience = claims.get("aud")
    if settings.JWT_EXPECTED_AUDIENCE:
        audiences = audience if isinstance(audience, list) else [audience]
        if settings.JWT_EXPECTED_AUDIENCE not in audiences:
            raise HTTPException(
                status_code=status.HTTP_401_UNAUTHORIZED,
                detail="Invalid token audience",
            )

    raw_roles = (
        claims.get("roles")
        or claims.get("role")
        or claims.get("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")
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
        tenant_id=(
            claims.get("tenant_id")
            or claims.get("tenant")
            or claims.get("tid")
            or settings.DEFAULT_TENANT_ID
        ),
    )


_FINANCE_ADMIN_ROLES = {"FinanceSpecialist", "Backoffice", "Admin"}
_INVESTOR_ROLES = {"Investor"}


async def require_finance_admin(user: UserContext = Depends(get_current_user)) -> UserContext:
    """Ensure the current user has a finance-admin role."""
    if not any(role in _FINANCE_ADMIN_ROLES for role in user.roles):
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="Insufficient permissions for finance admin operations",
        )
    return user


async def require_investor(user: UserContext = Depends(get_current_user)) -> UserContext:
    """Ensure the current user has the Investor role."""
    if not any(role in _INVESTOR_ROLES for role in user.roles):
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="Insufficient permissions for investor operations",
        )
    return user
