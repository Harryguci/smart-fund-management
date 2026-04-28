"""LLM service with provider-based client selection."""

from langchain_core.prompts import ChatPromptTemplate
from langchain_openai import ChatOpenAI

from app.core.config import settings

# Lazy-init singleton for connection reuse across requests.
_llm = None

BASE_SYSTEM_PROMPT = (
    "You are a financial document assistant. Answer the user's question "
    "based solely on the provided context from fund documents. "
    "If the context does not contain relevant information, say so. "
    "Do not make up information. Be concise and factual."
)

LANGUAGE_INSTRUCTIONS = {
    "en": "Answer in English.",
    "vi": "Trả lời bằng tiếng Việt.",
}

SYSTEM_PROMPT = f"{BASE_SYSTEM_PROMPT} {LANGUAGE_INSTRUCTIONS['en']}"

PROMPT = ChatPromptTemplate.from_messages(
    [
        ("system", SYSTEM_PROMPT),
        ("human", "Context:\n{context}\n\nQuestion: {question}"),
    ]
)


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


async def generate_answer(question: str, context_chunks: list[str], language: str = "en") -> str:
    """
    Generate an answer from the given question and context chunks.

    Uses a LangChain prompt template + ChatVLLM for structured generation.
    Returns an empty string if the LLM returns no content.

    Args:
        question: The user's question.
        context_chunks: Retrieved document chunks for context.
        language: Desired response language ("en" or "vi").
    """
    llm = get_llm()
    prompt = _build_prompt(language)
    chain = prompt | llm

    context = "\n\n".join(
        f"[Source {i+1}]\n{c}" for i, c in enumerate(context_chunks)
    )

    response = await chain.ainvoke({"context": context, "question": question})
    return response.content or ""
