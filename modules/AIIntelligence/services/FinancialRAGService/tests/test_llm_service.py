from app.services import llm_service


def test_build_prompt_includes_structured_vi_response_instructions():
    prompt = llm_service._build_prompt("vi")
    system_message = prompt.messages[0]
    human_message = prompt.messages[1]

    assert "Trả lời bằng tiếng Việt." in system_message.prompt.template
    assert "Dữ liệu ETL / tài liệu" in system_message.prompt.template
    assert "Phân tích" in system_message.prompt.template
    assert "Ưu tiên tiếng Việt" in system_message.prompt.template
    assert "Ngữ cảnh:" in human_message.prompt.template
    assert "khai thác tối đa ngữ cảnh ETL" in human_message.prompt.template


def test_build_prompt_includes_structured_en_response_instructions():
    prompt = llm_service._build_prompt("en")
    system_message = prompt.messages[0]

    assert "Answer in English." in system_message.prompt.template
    assert "Evidence from ETL / documents" in system_message.prompt.template
    assert "Conclusion" in system_message.prompt.template
    assert "Use all relevant ETL context" in system_message.prompt.template


def test_build_prompt_uses_document_qa_system_prompt_when_document_focus():
    prompt = llm_service._build_prompt("en", document_focus=True)
    system_message = prompt.messages[0]

    assert "document Q&A assistant" in system_message.prompt.template
    assert "uploaded documents" in system_message.prompt.template


def test_build_prompt_includes_vietnamese_priority_for_vi():
    prompt = llm_service._build_prompt("vi")
    system_message = prompt.messages[0]
    human_message = prompt.messages[1]

    assert "Ưu tiên tiếng Việt" in system_message.prompt.template
    assert "Ngữ cảnh:" in human_message.prompt.template
    assert "Câu hỏi:" in human_message.prompt.template
