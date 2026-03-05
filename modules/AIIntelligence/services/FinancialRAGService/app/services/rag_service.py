"""RAG query service: retrieve + generate."""

from app.core.config import settings
from app.db.repositories.chunk_repository import ChunkRepository
from app.services.embedding_service import embed_text
from app.services.llm_service import generate_answer


async def query_fund(
    *,
    fund_id: str,
    question: str,
    session,
) -> tuple[str, float, list[tuple[str, str, int, str]]]:
    """
    Run RAG: embed question, retrieve top-k chunks, generate answer.

    Returns:
        (answer, confidence, sources)
        sources: list of (document_id, title, page, snippet)
    """
    top_k = settings.RAG_TOP_K

    query_embedding = await embed_text(question)
    if not query_embedding:
        return (
            "Embedding service is not configured. Set OPENAI_API_KEY to enable document Q&A.",
            0.0,
            [],
        )

    chunk_repo = ChunkRepository(session)
    results = await chunk_repo.search_similar(
        fund_id=fund_id,
        query_embedding=query_embedding,
        top_k=top_k,
    )

    if not results:
        return (
            "No relevant documents found for this fund. Upload and index documents to enable Q&A.",
            0.0,
            [],
        )

    chunks = [c for c, _ in results]
    doc_map = {d.id: d for _, d in results}
    context_texts = [c.content for c in chunks]

    answer = await generate_answer(question, context_texts)
    if not answer:
        answer = (
            "LLM service is not configured. Set OPENAI_API_KEY to enable answer generation."
        )

    # Confidence: simple heuristic from number of relevant chunks and length
    confidence = min(0.95, 0.3 + 0.1 * len(chunks) + min(0.3, len(question) / 100))

    sources = []
    for chunk in chunks:
        doc = doc_map[chunk.document_id]
        snippet = chunk.content[:200] + "..." if len(chunk.content) > 200 else chunk.content
        sources.append((doc.id, doc.title, chunk.page, snippet))

    return answer, confidence, sources
