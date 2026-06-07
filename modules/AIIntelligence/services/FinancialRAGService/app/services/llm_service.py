"""LLM service with provider-based client selection."""

from langchain_core.prompts import ChatPromptTemplate
from langchain_openai import ChatOpenAI

from app.core.config import settings

# Lazy-init singleton for connection reuse across requests.
_llm = None

DOCUMENT_QA_SYSTEM_PROMPT = (
    "You are a document Q&A assistant for fund investors and administrators. "
    "Answer using only the provided document excerpts. Cite the document title and page "
    "when stating facts. If the excerpts do not contain enough information, say clearly "
    "that the answer is not in the uploaded documents. Do not invent figures or clauses. "
    "Be factual, specific, and helpful. Prefer a short structured answer with Markdown "
    "bullets when listing multiple points. "
    "Fund documents are often in Vietnamese: when answering in Vietnamese, reuse exact "
    "Vietnamese terms, numbers, and proper nouns from the excerpts (do not strip diacritics)."
)

VIETNAMESE_PRIORITY_INSTRUCTION = (
    "Ưu tiên tiếng Việt: nhiều tài liệu quỹ và câu hỏi người dùng dùng tiếng Việt. "
    "Giữ nguyên thuật ngữ, số liệu và dấu tiếng Việt từ ngữ cảnh; không phiên âm "
    "sang tiếng Anh trừ khi người dùng yêu cầu tiếng Anh."
)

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
    "Do not invent figures. Be factual, specific, and helpful. Use all relevant ETL context "
    "that is available instead of only the single most recent line. Prefer synthesis across "
    "multiple ETL snapshots when they exist. Start with the direct answer, then explain the "
    "evidence, trend, and implications. When available, include as-of dates, units, currency, "
    "and whether the figure is current, historical, estimated, or from market/news context. "
    "For recent news or market questions, summarize the key development first, then compare it "
    "with the ETL facts or document evidence and explain why it matters. If the user asks about "
    "a metric such as NAV, AUM, return, or investor count, state the value first, then add the "
    "trend, supporting ETL facts, and any meaningful caveats. "
    "Use clear Markdown structure with short headings and flat bullet lists when that improves "
    "readability. Avoid filler, but do not under-answer. "
    "When answering in Vietnamese, preserve Vietnamese financial terms from the context "
    "(NAV, AUM, phí quản lý, rút vốn, v.v.) with correct diacritics."
)

LANGUAGE_INSTRUCTIONS = {
    "en": "Answer in English.",
    "vi": "Trả lời bằng tiếng Việt.",
}

RESPONSE_STYLE_INSTRUCTIONS = {
    "en": (
        "Response style: unless the answer is truly unavailable, give at least 3 concise "
        "paragraphs or 4-6 bullet points. Prefer this structure when possible: "
        "`**1. Direct answer**`, `**2. Evidence from ETL / documents**`, "
        "`**3. Analysis**`, `**4. Risks / caveats**`, `**5. Conclusion**`. "
        "For news questions, add a short `**Sources**` note that references the retrieved "
        "article titles/domains when useful. If there are multiple ETL snapshots, compare them "
        "instead of repeating each snapshot independently."
    ),
    "vi": (
        "Phong cách trả lời: trừ khi thực sự không có dữ liệu, hãy trả lời ít nhất 3 đoạn ngắn "
        "hoặc 4-6 gạch đầu dòng. Ưu tiên cấu trúc: `**1. Trả lời trực tiếp**`, "
        "`**2. Dữ liệu ETL / tài liệu**`, `**3. Phân tích**`, `**4. Rủi ro / lưu ý**`, "
        "`**5. Kết luận**`. Với câu hỏi tin tức, thêm mục `**Nguồn**` nếu có thể để người dùng "
        "cuối bấm vào bài gốc. Nếu có nhiều snapshot ETL, hãy so sánh xu hướng thay vì lặp lại "
        "từng snapshot riêng lẻ."
    ),
}

HUMAN_PROMPT_TEMPLATES = {
    "en": (
        "Context:\n{context}\n\nQuestion: {question}\n\n"
        "Write the answer for an in-app chat panel. Use the context exhaustively but do not "
        "copy it verbatim. Synthesize the ETL snapshots, narrative documents, and any news/web "
        "results into a clear explanation with headings and bullet points where helpful. "
        "If the context contains multiple ETL snapshots or narratives, compare them across dates "
        "and highlight the most decision-relevant facts."
    ),
    "vi": (
        "Ngữ cảnh:\n{context}\n\nCâu hỏi: {question}\n\n"
        "Viết câu trả lời cho khung chat trong ứng dụng. Hãy khai thác tối đa ngữ cảnh ETL, "
        "tài liệu và tin tức/web nếu có, nhưng không chép nguyên văn. Tổng hợp thành một câu "
        "trả lời rõ ràng với tiêu đề, gạch đầu dòng và phần phân tích. Nếu có nhiều snapshot ETL "
        "hoặc nhiều tài liệu narrative, hãy so sánh theo mốc thời gian và nhấn mạnh dữ liệu quan trọng "
        "cho quyết định."
    ),
}


def get_llm():
    """Return a singleton chat model selected by LLM_PROVIDER."""
    global _llm
    if _llm is None:
        _llm = ChatOpenAI(
            model=settings.effective_llm_model,
            base_url=settings.effective_llm_base_url,
            api_key=settings.effective_llm_api_key,
            temperature=settings.RAG_LLM_TEMPERATURE,
            max_tokens=settings.RAG_LLM_MAX_TOKENS,
            timeout=settings.RAG_LLM_REQUEST_TIMEOUT_SECONDS,
            max_retries=2,
        )
    return _llm


def _build_prompt(language: str = "en", *, document_focus: bool = False):
    """Build a ChatPromptTemplate with the appropriate language instruction."""
    lang_instruction = LANGUAGE_INSTRUCTIONS.get(language, LANGUAGE_INSTRUCTIONS["en"])
    style_instruction = RESPONSE_STYLE_INSTRUCTIONS.get(
        language,
        RESPONSE_STYLE_INSTRUCTIONS["en"],
    )
    base = DOCUMENT_QA_SYSTEM_PROMPT if document_focus else BASE_SYSTEM_PROMPT
    system_parts = [base, lang_instruction, style_instruction]
    if language == "vi":
        system_parts.append(VIETNAMESE_PRIORITY_INSTRUCTION)
    system_prompt = " ".join(system_parts)
    human_template = HUMAN_PROMPT_TEMPLATES.get(
        language,
        HUMAN_PROMPT_TEMPLATES["en"],
    )
    return ChatPromptTemplate.from_messages(
        [
            ("system", system_prompt),
            ("human", human_template),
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
    document_focus: bool = False,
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
    prompt = _build_prompt(language, document_focus=document_focus)
    chain = prompt | llm

    context = _build_combined_context(
        fund_facts_text=fund_facts_text,
        client_context_text=client_context_text,
        context_chunks=context_chunks,
    )

    response = await chain.ainvoke({"context": context, "question": question})
    return response.content or ""
