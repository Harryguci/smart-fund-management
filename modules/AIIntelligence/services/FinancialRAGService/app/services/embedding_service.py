"""Embedding service using LangChain + vLLM (self-hosted).

Replaces the previous OpenAI-based embedding service.
Uses vLLM's OpenAI-compatible API with BAAI/bge-large-en-v1.5 via langchain-openai.
"""

from langchain_openai import OpenAIEmbeddings

from app.core.config import settings

# Lazy-init singleton for connection reuse across requests.
_embeddings = None


def get_embeddings():
    """Return a singleton embedding model instance based on provider."""
    global _embeddings
    if _embeddings is None:
        if settings.EMBEDDING_PROVIDER == "voyage":
            from langchain_voyageai import VoyageAIEmbeddings

            _embeddings = VoyageAIEmbeddings(
                model=settings.effective_embedding_model,
                voyage_api_key=settings.VOYAGE_API_KEY,
            )
        else:
            # Fallback to OpenAI-compatible (e.g. self-hosted vLLM)
            _embeddings = OpenAIEmbeddings(
                model=settings.effective_embedding_model,
                base_url=settings.effective_self_hosted_embedding_base_url,
                api_key=settings.effective_self_hosted_embedding_api_key,
            )
    return _embeddings


async def embed_text(text: str) -> list[float]:
    """Embed a single text string and return the vector."""
    emb = get_embeddings()
    return await emb.aembed_query(text)


async def embed_texts(texts: list[str]) -> list[list[float]]:
    """Embed multiple texts in one batch call."""
    if not texts:
        return []
    emb = get_embeddings()
    return await emb.aembed_documents(texts)
