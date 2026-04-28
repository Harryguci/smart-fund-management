"""RAG query service using direct DB vector search + LLM generation.

Replaces the previous LangChain PGVector approach with a direct flow:
1. Embed the question using embedding_service
2. Search for similar chunks via ChunkRepository (which queries rag.rag_chunks)
3. Format context from retrieved chunks
4. Generate answer using LLM via llm_service

This ensures query and ingestion use the same storage (rag.rag_chunks table).
"""

import logging
from pathlib import Path

logger = logging.getLogger(__name__)

from app.core.config import settings
from app.db.repositories.chunk_repository import ChunkRepository
from app.services.embedding_service import embed_text
from app.services.llm_service import generate_answer

SYSTEM_PROMPT = (
    "You are a financial document assistant. Answer the user's question "
    "based solely on the provided context from fund documents. "
    "If the context does not contain relevant information, say so. "
    "Do not make up information. Be concise and factual."
)


async def query_fund(
    *,
    fund_id: str,
    tenant_id: str,
    question: str,
    session,
    language: str = "en",
) -> tuple[str, float, list[tuple[str, str, int, str, float, str]]]:
    """
    Run RAG: embed question, retrieve relevant chunks via vector search,
    then generate answer using the LLM.

    Returns:
        (answer, confidence, sources)
        sources: list of (document_id, title, page, snippet, similarity, chunk_id)
    """
    try:
        # 1. Embed the question
        query_embedding = await embed_text(question)
        if not query_embedding:
            return (
                "Failed to embed the question. Embedding service may be unavailable.",
                0.0,
                [],
            )

        # 2. Search for similar chunks using the passed session
        chunk_repo = ChunkRepository(session)
        results = await chunk_repo.search_similar(
            fund_id=fund_id,
            tenant_id=tenant_id,
            query_embedding=query_embedding,
            top_k=settings.RAG_TOP_K,
        )

        # 3. Build context chunks and sources from results
        context_chunks = []
        sources = []
        for chunk, doc, score in results:
            context_chunks.append(chunk.content)
            snippet = (
                chunk.content[:200] + "..."
                if len(chunk.content) > 200
                else chunk.content
            )
            sources.append(
                (doc.id, doc.title, chunk.page, snippet, round(float(score), 4), chunk.id)
            )

        # 4. If no relevant documents found
        if not context_chunks:
            logger.info(
                "No relevant chunks found for fund=%s tenant=%s",
                fund_id,
                tenant_id,
            )
            return (
                "I could not find any relevant information in the uploaded documents "
                "for this fund. The question may be outside the scope of the available documents.",
                0.0,
                [],
            )

        # 5. Generate answer using LLM with context
        answer = await generate_answer(question, context_chunks, language=language)
        if not answer:
            answer = "I could not generate an answer based on the available documents."

        # Confidence heuristic based on number of relevant chunks and question length
        confidence = min(
            0.95,
            0.3 + 0.1 * len(context_chunks) + min(0.3, len(question) / 100),
        )

        logger.info(
            "Query answered: fund=%s tenant=%s chunks=%d confidence=%.2f",
            fund_id,
            tenant_id,
            len(context_chunks),
            confidence,
        )

        return answer, confidence, sources

    except Exception as e:
        logger.error("RAG query failed: %s", e, exc_info=True)
        if "Connection" in str(type(e).__name__):
            return (
                "AI backend is unreachable. Verify provider credentials/endpoints.",
                0.0,
                [],
            )
        return (
            f"An error occurred while processing your query: {str(e)}",
            0.0,
            [],
        )


