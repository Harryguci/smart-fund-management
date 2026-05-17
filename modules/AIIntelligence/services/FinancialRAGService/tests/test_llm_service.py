from app.services import llm_service


def test_build_prompt_includes_structured_vi_response_instructions():
    prompt = llm_service._build_prompt("vi")
    system_message = prompt.messages[0]
    human_message = prompt.messages[1]

    assert "Trả lời bằng tiếng Việt." in system_message.prompt.template
    assert "Trả lời ngắn" in system_message.prompt.template
    assert "Bối cảnh" in system_message.prompt.template
    assert "not overly terse" in human_message.prompt.template


def test_build_prompt_includes_structured_en_response_instructions():
    prompt = llm_service._build_prompt("en")
    system_message = prompt.messages[0]

    assert "Answer in English." in system_message.prompt.template
    assert "Direct answer" in system_message.prompt.template
    assert "Context" in system_message.prompt.template
