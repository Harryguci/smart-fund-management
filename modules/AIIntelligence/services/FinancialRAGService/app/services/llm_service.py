"""LLM service for RAG answer generation."""

from openai import AsyncOpenAI

from app.core.config import settings


def _client() -> AsyncOpenAI | None:
    if not settings.OPENAI_API_KEY:
        return None
    return AsyncOpenAI(api_key=settings.OPENAI_API_KEY)


async def generate_answer(question: str, context_chunks: list[str]) -> str | None:
    """
    Generate an answer from the given question and context chunks.
    Returns None if LLM is not configured.
    """
    client = _client()
    if not client:
        return None

    context = "\n\n".join(f"[Source {i+1}]\n{c}" for i, c in enumerate(context_chunks))

    messages = [
        {
            "role": "system",
            "content": (
                "You are a financial document assistant. Answer the user's question "
                "based solely on the provided context from fund documents. "
                "If the context does not contain relevant information, say so. "
                "Do not make up information. Be concise and factual."
            ),
        },
        {
            "role": "user",
            "content": f"Context:\n{context}\n\nQuestion: {question}",
        },
    ]

    resp = await client.chat.completions.create(
        model=settings.RAG_LLM_MODEL,
        messages=messages,
        temperature=0.1,
    )
    return resp.choices[0].message.content or ""
