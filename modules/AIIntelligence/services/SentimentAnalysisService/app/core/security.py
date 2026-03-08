"""Authentication and authorization helpers for the SentimentAnalysisService."""

from __future__ import annotations

from typing import List, Optional

from fastapi import Depends, Header, HTTPException, Request, status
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
    request: Request,
    credentials: HTTPAuthorizationCredentials | None = Depends(_security_scheme),
) -> UserContext:
    """
    Extract user information from the bearer token.

    The ApiGateway is responsible for validating the JWT signature and lifetime.
    Here we first try to decode claims from the Bearer token. If that fails or
    the token is absent, we fall back to the trusted X-User-Id / X-User-Roles
    headers injected by the API Gateway after successful JWT validation.
    """
    # --- Attempt 1: decode from Bearer token ---
    if credentials is not None and credentials.scheme.lower() == "bearer":
        token = credentials.credentials
        try:
            claims = jwt.get_unverified_claims(token)
            subject = (
                claims.get("sub")
                or claims.get("user_id")
                or claims.get("client_id")
                or claims.get("uid")
            )
            if subject:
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
        except JWTError:
            pass  # Fall through to header-based auth

    # --- Attempt 2: trust Gateway-injected headers ---
    # The API Gateway validates the JWT and injects X-User-Id after success.
    # If this header is present we can trust the request is authenticated.
    x_user_id = request.headers.get("X-User-Id")
    if x_user_id:
        x_user_roles_raw = request.headers.get("X-User-Roles", "")
        roles_from_header = [r.strip() for r in x_user_roles_raw.split(",") if r.strip()]
        x_user_name = request.headers.get("X-User-Name")
        return UserContext(sub=x_user_id, roles=roles_from_header, name=x_user_name)

    # --- Neither source provided a valid identity ---
    raise HTTPException(
        status_code=status.HTTP_401_UNAUTHORIZED,
        detail="Not authenticated",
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

