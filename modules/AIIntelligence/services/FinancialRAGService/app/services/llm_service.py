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
    "Do not invent figures. Be factual, specific, and helpful. Prefer a short structured "
    "answer over a one-line reply. Start with the direct answer, then add the most relevant "
    "supporting details from context. When available, include as-of dates, units, currency, "
    "and whether the figure is current, historical, estimated, or from market/news context. "
    "For recent news or market questions, summarize the key development first, then note the "
    "main drivers or implications. If the user asks about a metric such as NAV, AUM, return, "
    "or investor count, state the value first and then add one or two supporting points. "
    "Use concise Markdown with short paragraphs or flat bullet lists when that improves "
    "readability. Avoid filler, but do not under-answer."
)

LANGUAGE_INSTRUCTIONS = {
    "en": "Answer in English.",
    "vi": "Trả lời bằng tiếng Việt.",
}

RESPONSE_STYLE_INSTRUCTIONS = {
    "en": (
        "Response style: unless the answer is truly unavailable, give at least 2 short "
        "sentences. For metric questions, use this pattern when possible: "
        "`**Direct answer:** ...` followed by `**Context:** ...`. For news questions, use: "
        "`**Summary:** ...` and `**Why it matters:** ...`."
    ),
    "vi": (
        "Phong cách trả lời: trừ khi thực sự không có dữ liệu, hãy trả lời ít nhất 2 câu ngắn. "
        "Với câu hỏi về chỉ số, ưu tiên mẫu: `**Trả lời ngắn:** ...` rồi đến "
        "`**Bối cảnh:** ...`. Với câu hỏi tin tức, ưu tiên: `**Tóm tắt:** ...` và "
        "`**Tác động:** ...`."
    ),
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
    style_instruction = RESPONSE_STYLE_INSTRUCTIONS.get(
        language,
        RESPONSE_STYLE_INSTRUCTIONS["en"],
    )
    system_prompt = f"{BASE_SYSTEM_PROMPT} {lang_instruction} {style_instruction}"
    return ChatPromptTemplate.from_messages(
        [
            ("system", system_prompt),
            (
                "human",
                "Context:\n{context}\n\nQuestion: {question}\n\n"
                "Write the answer for an in-app chat panel. Make it readable and not overly terse.",
            ),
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
