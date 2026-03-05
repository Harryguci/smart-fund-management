"""OpenAI embeddings for chunks and queries."""

from openai import AsyncOpenAI

from app.core.config import settings


def _client() -> AsyncOpenAI | None:
    if not settings.OPENAI_API_KEY:
        return None
    return AsyncOpenAI(api_key=settings.OPENAI_API_KEY)


async def embed_text(text: str) -> list[float] | None:
    """Embed a single text and return the vector, or None if disabled."""
    client = _client()
    if not client:
        return None
    resp = await client.embeddings.create(
        model=settings.RAG_EMBEDDING_MODEL,
        input=text,
    )
    return resp.data[0].embedding


async def embed_texts(texts: list[str]) -> list[list[float]] | None:
    """Embed multiple texts in one batch call."""
    if not texts:
        return []
    client = _client()
    if not client:
        return None
    resp = await client.embeddings.create(
        model=settings.RAG_EMBEDDING_MODEL,
        input=texts,
    )
    # Preserve order by index
    by_index = {d.index: d.embedding for d in resp.data}
    return [by_index[i] for i in range(len(texts))]
