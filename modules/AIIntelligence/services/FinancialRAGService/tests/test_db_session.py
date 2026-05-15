from app.db import session as db_session


def test_get_async_session_local_uses_database_url(monkeypatch):
    created = {}

    def fake_create_async_engine(url, echo):
        created["url"] = url
        created["echo"] = echo
        return object()

    def fake_async_sessionmaker(bind, expire_on_commit, class_):
        created["bind"] = bind
        created["expire_on_commit"] = expire_on_commit
        created["class_"] = class_
        return "session-factory"

    monkeypatch.setattr(db_session.settings, "DATABASE_URL", "postgresql://user:pass@localhost:5432/rag")
    monkeypatch.setattr(db_session, "engine", None)
    monkeypatch.setattr(db_session, "AsyncSessionLocal", None)
    monkeypatch.setattr(db_session, "_configured_database_url", None)
    monkeypatch.setattr(db_session, "create_async_engine", fake_create_async_engine)
    monkeypatch.setattr(db_session, "async_sessionmaker", fake_async_sessionmaker)

    session_factory = db_session.get_async_session_local()

    assert session_factory == "session-factory"
    assert created["url"] == "postgresql+asyncpg://user:pass@localhost:5432/rag"


def test_get_async_session_local_returns_none_without_database_url(monkeypatch):
    monkeypatch.setattr(db_session.settings, "DATABASE_URL", None)
    monkeypatch.setattr(db_session, "engine", object())
    monkeypatch.setattr(db_session, "AsyncSessionLocal", "stale-factory")
    monkeypatch.setattr(db_session, "_configured_database_url", "postgresql://old")

    session_factory = db_session.get_async_session_local()

    assert session_factory is None
    assert db_session.engine is None
    assert db_session.AsyncSessionLocal is None
    assert db_session._configured_database_url is None
