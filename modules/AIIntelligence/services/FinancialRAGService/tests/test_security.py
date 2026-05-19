from datetime import datetime, timedelta, timezone

import pytest
from fastapi import HTTPException
from fastapi.security import HTTPAuthorizationCredentials
from jose import jwt

from app.core.security import get_current_user, require_investor


def _make_token(payload: dict) -> str:
    # Signature is not verified in-service because gateway does validation.
    return jwt.encode(payload, "test-secret", algorithm="HS256")


@pytest.mark.anyio
async def test_get_current_user_extracts_tenant_and_roles():
    token = _make_token(
        {
            "sub": "user-1",
            "roles": ["FinanceSpecialist"],
            "tenant_id": "tenant-a",
            "exp": int((datetime.now(timezone.utc) + timedelta(minutes=5)).timestamp()),
        }
    )
    creds = HTTPAuthorizationCredentials(scheme="Bearer", credentials=token)

    user = await get_current_user(creds)

    assert user.sub == "user-1"
    assert user.tenant_id == "tenant-a"
    assert "FinanceSpecialist" in user.roles


@pytest.mark.anyio
async def test_get_current_user_rejects_expired_token():
    token = _make_token(
        {
            "sub": "user-1",
            "roles": ["Admin"],
            "exp": int((datetime.now(timezone.utc) - timedelta(minutes=1)).timestamp()),
        }
    )
    creds = HTTPAuthorizationCredentials(scheme="Bearer", credentials=token)

    with pytest.raises(HTTPException) as exc_info:
        await get_current_user(creds)

    assert exc_info.value.status_code == 401


@pytest.mark.anyio
async def test_require_investor_allows_investor_role():
    token = _make_token(
        {
            "sub": "inv-1",
            "roles": ["Investor"],
            "tenant_id": "tenant-a",
            "exp": int((datetime.now(timezone.utc) + timedelta(minutes=5)).timestamp()),
        }
    )
    creds = HTTPAuthorizationCredentials(scheme="Bearer", credentials=token)
    user = await get_current_user(creds)
    result = await require_investor(user)
    assert result.sub == "inv-1"


@pytest.mark.anyio
async def test_require_investor_rejects_finance_admin():
    token = _make_token(
        {
            "sub": "admin-1",
            "roles": ["FinanceSpecialist"],
            "tenant_id": "tenant-a",
            "exp": int((datetime.now(timezone.utc) + timedelta(minutes=5)).timestamp()),
        }
    )
    creds = HTTPAuthorizationCredentials(scheme="Bearer", credentials=token)
    user = await get_current_user(creds)

    with pytest.raises(HTTPException) as exc_info:
        await require_investor(user)

    assert exc_info.value.status_code == 403
