"""LLM service with provider-based client selection."""

from langchain_core.prompts import ChatPromptTemplate
from langchain_openai import ChatOpenAI

from app.core.config import settings

# Lazy-init singleton for connection reuse across requests.
_llm = None

BASE_SYSTEM_PROMPT = (
    "You are a financial research assistant for fund administrators. Answer using "
    "the provided context only. When the context includes **Authoritative fund metrics** "
    "(from Fund Balance), use those values for NAV, AUM, investor counts, currency, status, "
    "and as-of dates. Structured ETL snapshots are the primary source of truth for latest "
    "NAV, fund, investor-cohort, and deterministic narrative facts from ETL pipelines. "
    "System news articles retrieved from NewsCrawler are the primary source for recent "
    "ticker/company news questions. "
    "Excerpts from uploaded fund documents are the primary long-form narrative source for "
    "qualitative or legal detail from PDFs. Web search results may be included for recent "
    "or external facts. If authoritative metrics and document excerpts disagree on numbers, "
    "trust the authoritative metrics. If the context does not support an answer, say so. "
    "Do not invent figures. Be concise and factual."
)

LANGUAGE_INSTRUCTIONS = {
    "en": "Answer in English.",
    "vi": "Trả lời bằng tiếng Việt.",
}


def get_llm():
    """Return a singleton chat model selected by LLM_PROVIDER."""
    global _llm
    if _llm is None:
        if settings.LLM_PROVIDER == "gemini":
            from langchain_google_genai import ChatGoogleGenerativeAI

            _llm = ChatGoogleGenerativeAI(
                model=settings.effective_llm_model,
                google_api_key=settings.GEMINI_API_KEY,
                temperature=settings.RAG_LLM_TEMPERATURE,
                max_output_tokens=settings.RAG_LLM_MAX_TOKENS,
            )
        else:
            _llm = ChatOpenAI(
                model=settings.effective_llm_model,
                base_url=settings.effective_self_hosted_llm_base_url,
                api_key=settings.effective_self_hosted_llm_api_key,
                temperature=settings.RAG_LLM_TEMPERATURE,
                max_tokens=settings.RAG_LLM_MAX_TOKENS,
            )
    return _llm


def _build_prompt(language: str = "en"):
    """Build a ChatPromptTemplate with the appropriate language instruction."""
    lang_instruction = LANGUAGE_INSTRUCTIONS.get(language, LANGUAGE_INSTRUCTIONS["en"])
    system_prompt = f"{BASE_SYSTEM_PROMPT} {lang_instruction}"
    return ChatPromptTemplate.from_messages(
        [
            ("system", system_prompt),
            ("human", "Context:\n{context}\n\nQuestion: {question}"),
        ]
    )


def _build_combined_context(
    *,
    fund_facts_text: str | None,
    client_context_text: str | None,
    context_chunks: list[str],
) -> str:
    sections: list[str] = []
    if fund_facts_text and fund_facts_text.strip():
        sections.append(
            "### Authoritative fund metrics (from Fund Balance; prefer for NAV/AUM/counts)\n"
            + fund_facts_text.strip()
        )
    if client_context_text and client_context_text.strip():
        sections.append(
            "### Additional context from the application (UI)\n" + client_context_text.strip()
        )
    if context_chunks:
        doc_block = "\n\n".join(
            f"[Document excerpt {i+1}]\n{c}" for i, c in enumerate(context_chunks)
        )
        sections.append("### Excerpts from uploaded fund documents\n" + doc_block)
    if not sections:
        return "(No context was retrieved for this question.)"
    return "\n\n".join(sections)


async def generate_answer(
    question: str,
    context_chunks: list[str],
    language: str = "en",
    *,
    fund_facts_text: str | None = None,
    client_context_text: str | None = None,
) -> str:
    """
    Generate an answer from the question, optional fund metrics, UI context,
    and retrieved context chunks (documents, ETL snapshots, web results).

    Returns an empty string if the LLM returns no content.

    Args:
        question: The user's question.
        context_chunks: Retrieved context snippets (documents, structured data, web).
        language: Desired response language ("en" or "vi").
        fund_facts_text: Optional live fund summary from the Fund Balance admin API.
        client_context_text: Optional serialized context from the client application.
    """
    llm = get_llm()
    prompt = _build_prompt(language)
    chain = prompt | llm

    context = _build_combined_context(
        fund_facts_text=fund_facts_text,
        client_context_text=client_context_text,
        context_chunks=context_chunks,
    )

    response = await chain.ainvoke({"context": context, "question": question})
    return response.content or ""
