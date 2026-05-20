"""Tests for GET /api/v1/articles/changes incremental sync endpoint."""

from __future__ import annotations

import uuid
from datetime import datetime, timedelta
from types import SimpleNamespace
from typing import Optional, Sequence

import pytest
from fastapi import FastAPI
from fastapi.testclient import TestClient

from app.api.v1 import articles as articles_module


def _make_article(
    *,
    article_id: uuid.UUID,
    crawled_at: datetime,
    title: str = "Test article",
) -> SimpleNamespace:
    return SimpleNamespace(
        id=article_id,
        url=f"https://example.com/{article_id}",
        source="cafef",
        title=title,
        summary="Summary",
        content="Content body",
        author="Author",
        published_at=crawled_at,
        crawled_at=crawled_at,
        thumbnail_url=None,
        file_path=None,
        tickers=["HPG"],
        tags=[],
        metadata_={"entity_keys": ["hpg"]},
    )


class FakeArticleRepository:
    """In-memory cursor simulation for API tests."""

    def __init__(self, rows: Sequence[SimpleNamespace]) -> None:
        self._rows = sorted(rows, key=lambda r: (r.crawled_at, r.id))

    async def list_articles_after_cursor(
        self,
        after_crawled_at: Optional[datetime] = None,
        after_id: Optional[uuid.UUID] = None,
        limit: int = 200,
    ):
        safe_limit = min(max(limit, 1), 200)
        filtered = []
        for row in self._rows:
            if after_crawled_at is None:
                filtered.append(row)
                continue
            tie_breaker = after_id or uuid.UUID(int=0)
            if row.crawled_at > after_crawled_at:
                filtered.append(row)
            elif row.crawled_at == after_crawled_at and row.id > tie_breaker:
                filtered.append(row)
        return filtered[:safe_limit]


@pytest.fixture
def client_with_repo():
    base_time = datetime(2026, 5, 20, 10, 0, 0)
    rows = [
        _make_article(
            article_id=uuid.UUID("00000000-0000-0000-0000-000000000001"),
            crawled_at=base_time,
            title="First",
        ),
        _make_article(
            article_id=uuid.UUID("00000000-0000-0000-0000-000000000002"),
            crawled_at=base_time + timedelta(minutes=1),
            title="Second",
        ),
        _make_article(
            article_id=uuid.UUID("00000000-0000-0000-0000-000000000003"),
            crawled_at=base_time + timedelta(minutes=2),
            title="Third",
        ),
    ]
    fake_repo = FakeArticleRepository(rows)

    test_app = FastAPI()
    test_app.include_router(articles_module.router, prefix="/api/v1")

    async def override_repo():
        return fake_repo

    test_app.dependency_overrides[articles_module._get_repo] = override_repo
    with TestClient(test_app) as client:
        yield client, base_time, rows
    test_app.dependency_overrides.clear()


def test_changes_first_page_has_more(client_with_repo):
    client, _, _ = client_with_repo
    response = client.get("/api/v1/articles/changes", params={"limit": 2})
    assert response.status_code == 200
    payload = response.json()
    assert payload["limit"] == 2
    assert payload["has_more"] is True
    assert len(payload["items"]) == 2
    assert payload["items"][0]["title"] == "First"
    assert payload["items"][1]["title"] == "Second"


def test_changes_second_page_no_duplicates(client_with_repo):
    client, _, _ = client_with_repo
    first = client.get("/api/v1/articles/changes", params={"limit": 2}).json()
    last = first["items"][-1]

    second = client.get(
        "/api/v1/articles/changes",
        params={
            "limit": 2,
            "after_crawled_at": last["crawled_at"],
            "after_id": last["id"],
        },
    ).json()

    assert second["has_more"] is False
    assert len(second["items"]) == 1
    assert second["items"][0]["title"] == "Third"

    first_ids = {item["id"] for item in first["items"]}
    second_ids = {item["id"] for item in second["items"]}
    assert first_ids.isdisjoint(second_ids)


def test_changes_empty_when_cursor_at_end(client_with_repo):
    client, _, rows = client_with_repo
    last_row = rows[-1]
    response = client.get(
        "/api/v1/articles/changes",
        params={
            "after_crawled_at": last_row.crawled_at.isoformat(),
            "after_id": str(last_row.id),
        },
    )
    payload = response.json()
    assert payload["items"] == []
    assert payload["has_more"] is False


def test_changes_full_backfill_when_no_cursor(client_with_repo):
    client, _, rows = client_with_repo
    response = client.get("/api/v1/articles/changes", params={"limit": 200})
    payload = response.json()
    assert len(payload["items"]) == len(rows)
    assert payload["has_more"] is False


@pytest.mark.asyncio
async def test_repository_cursor_ordering():
    repo = FakeArticleRepository(
        [
            _make_article(
                article_id=uuid.UUID("00000000-0000-0000-0000-000000000010"),
                crawled_at=datetime(2026, 1, 1, 12, 0, 0),
            ),
            _make_article(
                article_id=uuid.UUID("00000000-0000-0000-0000-000000000011"),
                crawled_at=datetime(2026, 1, 1, 12, 0, 0),
            ),
        ]
    )
    page = await repo.list_articles_after_cursor(limit=1)
    assert len(page) == 1
    assert page[0].id == uuid.UUID("00000000-0000-0000-0000-000000000010")

    page2 = await repo.list_articles_after_cursor(
        after_crawled_at=page[0].crawled_at,
        after_id=page[0].id,
        limit=1,
    )
    assert len(page2) == 1
    assert page2[0].id == uuid.UUID("00000000-0000-0000-0000-000000000011")
