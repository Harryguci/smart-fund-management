import sys
import os

# Add the app directory to sys.path
sys.path.append(os.path.abspath(os.path.join(os.path.dirname(__file__), "../../../../modules/AIIntelligence/services/FinancialRAGService")))

from app.core.config import Settings

def test_config():
    print("Testing Voyage configuration...")
    s = Settings(EMBEDDING_PROVIDER="voyage", VOYAGE_API_KEY="test")
    issues = s.validate_embedding_provider_config()
    print(f"Voyage issues: {issues}")
    assert len(issues) == 0

    print("\nTesting Self-hosted configuration (missing URL)...")
    s = Settings(
        EMBEDDING_PROVIDER="self_hosted", 
        SELF_HOSTED_EMBEDDING_BASE_URL="",
        VLLM_EMBEDDING_BASE_URL=""
    )
    issues = s.validate_embedding_provider_config()
    print(f"Self-hosted issues: {issues}")
    assert "embedding.self_hosted.base_url:not_configured" in issues

    print("\nTesting Self-hosted configuration (valid)...")
    s = Settings(
        EMBEDDING_PROVIDER="self_hosted", 
        SELF_HOSTED_EMBEDDING_BASE_URL="http://localhost:8002/v1",
        SELF_HOSTED_EMBEDDING_MODEL="test-model"
    )
    issues = s.validate_embedding_provider_config()
    print(f"Self-hosted issues: {issues}")
    assert len(issues) == 0
    assert s.effective_embedding_model == "test-model"

    print("\nAll tests passed!")

if __name__ == "__main__":
    test_config()
