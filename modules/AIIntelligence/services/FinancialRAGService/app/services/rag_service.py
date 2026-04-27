"""RAG query service using LangChain retrieval chain.

Uses LangChain's create_retrieval_chain with PGVector vector store for
retrieval-augmented generation via provider-selected models.

Replaces the previous direct SQLAlchemy + OpenAI approach.
"""

import logging
import json
import time
import inspect
from pathlib import Path

logger = logging.getLogger(__name__)

from langchain_classic.chains import create_retrieval_chain
from langchain_classic.chains.combine_documents import create_stuff_documents_chain
from langchain_core.documents import Document
from langchain_core.prompts import ChatPromptTemplate
from langchain_postgres import PGVector

from app.core.config import settings
from app.services.embedding_service import get_embeddings
from app.services.llm_service import get_llm

# Lazy-init singleton for connection reuse across requests.
_vectorstore = None
_rag_chain = None

_DEBUG_LOG_PATH = Path("debug-cd80e8.log")


def _debug_log(*, run_id: str, hypothesis_id: str, location: str, message: str, data: dict):
    payload = {
        "sessionId": "cd80e8",
        "runId": run_id,
        "hypothesisId": hypothesis_id,
        "location": location,
        "message": message,
        "data": data,
        "timestamp": int(time.time() * 1000),
    }
    try:
        _DEBUG_LOG_PATH.parent.mkdir(parents=True, exist_ok=True)
        with _DEBUG_LOG_PATH.open("a", encoding="utf-8") as f:
            f.write(json.dumps(payload, ensure_ascii=False) + "\n")
    except Exception:
        pass

SYSTEM_PROMPT = (
    "You are a financial document assistant. Answer the user's question "
    "based solely on the provided context from fund documents. "
    "If the context does not contain relevant information, say so. "
    "Do not make up information. Be concise and factual."
)

PROMPT = ChatPromptTemplate.from_messages(
    [
        ("system", SYSTEM_PROMPT),
        ("human", "Context:\n{context}\n\nQuestion: {input}"),
    ]
)


def _get_vectorstore() -> PGVector | None:
    """Return a singleton PGVector instance."""
    global _vectorstore
    # #region agent log
    _debug_log(
        run_id="diagnose-vectorstore",
        hypothesis_id="H1",
        location="app/services/rag_service.py:_get_vectorstore:entry",
        message="Entering vectorstore initialization",
        data={
            "has_cached_vectorstore": _vectorstore is not None,
            "has_database_url": bool(settings.DATABASE_URL),
            "embedding_provider": settings.EMBEDDING_PROVIDER,
            "llm_provider": settings.LLM_PROVIDER,
        },
    )
    # #endregion
    if _vectorstore is not None:
        return _vectorstore
    if not settings.DATABASE_URL:
        # #region agent log
        _debug_log(
            run_id="diagnose-vectorstore",
            hypothesis_id="H2",
            location="app/services/rag_service.py:_get_vectorstore:no_db_url",
            message="Vectorstore skipped because DATABASE_URL is missing",
            data={"has_database_url": False},
        )
        # #endregion
        return None

    try:
        # `query_fund` uses chain.ainvoke(), so PGVector must run in async mode.
        conn_str = settings.DATABASE_URL.replace(
            "postgresql://", "postgresql+asyncpg://"
        )
        # #region agent log
        _debug_log(
            run_id="diagnose-vectorstore",
            hypothesis_id="H3",
            location="app/services/rag_service.py:_get_vectorstore:before_pgvector",
            message="Creating PGVector instance",
            data={
                "conn_prefix": conn_str.split("@")[0],
                "collection_name": "rag_chunks",
                "embedding_model": settings.effective_embedding_model,
                "get_embeddings_module": getattr(get_embeddings, "__module__", "unknown"),
                "get_embeddings_file": getattr(getattr(get_embeddings, "__code__", None), "co_filename", "unknown"),
            },
        )
        # #endregion
        # #region agent log
        _debug_log(
            run_id="diagnose-vectorstore",
            hypothesis_id="H8",
            location="app/services/rag_service.py:_get_vectorstore:embedding_binding",
            message="Resolved get_embeddings binding details",
            data={
                "callable_repr": repr(get_embeddings),
                "source_head": (inspect.getsource(get_embeddings).splitlines()[0:2]),
            },
        )
        # #endregion

        _vectorstore = PGVector(
            embeddings=get_embeddings(),
            connection=conn_str,
            collection_name="rag_chunks",
            collection_metadata={"schema": "rag"},
            distance_strategy="cosine",
            pre_delete_collection=False,
            async_mode=True,
            create_extension=False,
        )
    except ImportError as e:
        # #region agent log
        _debug_log(
            run_id="diagnose-vectorstore",
            hypothesis_id="H4",
            location="app/services/rag_service.py:_get_vectorstore:import_error",
            message="ImportError while creating PGVector",
            data={"error_type": type(e).__name__, "error": str(e)},
        )
        # #endregion
        logger.error(
            "Missing dependency for PGVector: %s. "
            "Install 'psycopg2-binary' via `poetry add psycopg2-binary`.",
            e,
        )
        return None
    except Exception as e:
        # #region agent log
        _debug_log(
            run_id="diagnose-vectorstore",
            hypothesis_id="H5",
            location="app/services/rag_service.py:_get_vectorstore:exception",
            message="Non-import exception while creating PGVector",
            data={"error_type": type(e).__name__, "error": str(e)},
        )
        # #endregion
        logger.error("Failed to initialize PGVector: %s", e, exc_info=True)
        return None

    # #region agent log
    _debug_log(
        run_id="diagnose-vectorstore",
        hypothesis_id="H3",
        location="app/services/rag_service.py:_get_vectorstore:success",
        message="PGVector initialized successfully",
        data={"vectorstore_type": type(_vectorstore).__name__},
    )
    # #endregion
    return _vectorstore


def _build_rag_chain():
    """Build the LangChain RAG retrieval chain."""
    global _rag_chain
    if _rag_chain is not None:
        return _rag_chain

    vectorstore = _get_vectorstore()
    if vectorstore is None:
        # #region agent log
        _debug_log(
            run_id="diagnose-vectorstore",
            hypothesis_id="H6",
            location="app/services/rag_service.py:_build_rag_chain:no_vectorstore",
            message="RAG chain build aborted due to missing vectorstore",
            data={},
        )
        # #endregion
        return None

    try:
        # #region agent log
        _debug_log(
            run_id="diagnose-build-chain",
            hypothesis_id="H13",
            location="app/services/rag_service.py:_build_rag_chain:before_get_llm",
            message="Resolving LLM for RAG chain build",
            data={"llm_provider": settings.LLM_PROVIDER, "model": settings.effective_llm_model},
        )
        # #endregion
        llm = get_llm()
        # #region agent log
        _debug_log(
            run_id="diagnose-build-chain",
            hypothesis_id="H13",
            location="app/services/rag_service.py:_build_rag_chain:after_get_llm",
            message="LLM resolved for RAG chain build",
            data={"llm_type": type(llm).__name__},
        )
        # #endregion
        retriever = vectorstore.as_retriever(
            search_type="similarity",
            search_kwargs={"k": settings.RAG_TOP_K},
        )
        combine_docs_chain = create_stuff_documents_chain(llm, PROMPT)
        _rag_chain = create_retrieval_chain(retriever, combine_docs_chain)
        # #region agent log
        _debug_log(
            run_id="diagnose-build-chain",
            hypothesis_id="H13",
            location="app/services/rag_service.py:_build_rag_chain:success",
            message="RAG chain built successfully",
            data={"chain_type": type(_rag_chain).__name__},
        )
        # #endregion
        return _rag_chain
    except Exception as e:
        # #region agent log
        _debug_log(
            run_id="diagnose-build-chain",
            hypothesis_id="H14",
            location="app/services/rag_service.py:_build_rag_chain:exception",
            message="RAG chain build failed",
            data={"error_type": type(e).__name__, "error": str(e)},
        )
        # #endregion
        raise


async def query_fund(
    *,
    fund_id: str,
    tenant_id: str,
    question: str,
    session,  # Kept for backward compatibility; chain uses its own connection
) -> tuple[str, float, list[tuple[str, str, int, str, float, str]]]:
    """
    Run RAG: retrieve relevant chunks via PGVector, then generate answer.

    Returns:
        (answer, confidence, sources)
        sources: list of (document_id, title, page, snippet, similarity, chunk_id)
    """
    chain = _build_rag_chain()
    if chain is None:
        return (
            "Vector store is not configured. Set DATABASE_URL and ensure pgvector is installed.",
            0.0,
            [],
        )

    try:
        # #region agent log
        _debug_log(
            run_id="diagnose-chain-invoke",
            hypothesis_id="H9",
            location="app/services/rag_service.py:query_fund:before_ainvoke",
            message="Invoking RAG chain",
            data={"question_len": len(question), "fund_id": fund_id, "tenant_id": tenant_id},
        )
        # #endregion
        result = await chain.ainvoke(
            {
                "input": question,
            }
        )
        # #region agent log
        _debug_log(
            run_id="diagnose-chain-invoke",
            hypothesis_id="H9",
            location="app/services/rag_service.py:query_fund:after_ainvoke",
            message="RAG chain invoke succeeded",
            data={
                "has_answer": bool(result.get("answer", "")) if isinstance(result, dict) else False,
                "context_count": len(result.get("context", [])) if isinstance(result, dict) else -1,
            },
        )
        # #endregion

        answer = result.get("answer", "")
        context_docs = result.get("context", [])

        # Build sources from retrieved documents
        sources = []
        for doc in context_docs:
            metadata = doc.metadata or {}
            doc_id = metadata.get("document_id", metadata.get("id", "unknown"))
            title = metadata.get("title", "Untitled")
            page = metadata.get("page", 1)
            snippet = (
                doc.page_content[:200] + "..."
                if len(doc.page_content) > 200
                else doc.page_content
            )
            similarity = metadata.get("score", 0.5)
            chunk_id = metadata.get("chunk_id", metadata.get("id", ""))

            sources.append(
                (doc_id, title, page, snippet, round(float(similarity), 4), chunk_id)
            )

        # Confidence heuristic
        confidence = min(
            0.95,
            0.3 + 0.1 * len(context_docs) + min(0.3, len(question) / 100),
        )

        return answer, confidence, sources

    except Exception as e:
        # #region agent log
        _debug_log(
            run_id="diagnose-chain-invoke",
            hypothesis_id="H10",
            location="app/services/rag_service.py:query_fund:exception",
            message="RAG chain invoke failed",
            data={"error_type": type(e).__name__, "error": str(e)},
        )
        # #endregion
        if type(e).__name__ == "APIConnectionError":
            return ("AI backend is unreachable. Verify provider credentials/endpoints.", 0.0, [])
        return (
            f"An error occurred while processing your query: {str(e)}",
            0.0,
            [],
        )
