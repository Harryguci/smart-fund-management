"""Agent capability manifest endpoint."""

import pytest
from fastapi.testclient import TestClient

from app.core.config import settings
from app.main import app


@pytest.fixture
def client(monkeypatch: pytest.MonkeyPatch):
    monkeypatch.setattr(settings, "DATABASE_URL", None)
    with TestClient(app) as test_client:
        yield test_client


def test_agent_card_json(client: TestClient):
    response = client.get("/api/v1/agent-card.json")
    assert response.status_code == 200
    body = response.json()
    assert body["protocol"] == "smartfund-agent-manifest-v1"
    ids = {c["id"] for c in body["capabilities"]}
    assert "fund_qa" in ids
    assert "embeddings" in ids
    assert body["health"]["readiness"] == "/health/ready"
