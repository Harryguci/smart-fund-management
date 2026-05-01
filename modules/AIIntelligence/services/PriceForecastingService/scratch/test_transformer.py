import torch
import sys
import os

# Add app directory to path
sys.path.append(os.path.abspath(os.path.join(os.path.dirname(__file__), '..')))

from app.ml.models.transformer_model import FinancialTransformer

def test_transformer_forward():
    print("Testing FinancialTransformer forward pass...")
    
    # Model parameters
    batch_size = 4
    seq_len = 60
    num_tech = 6
    embed_dim = 1024
    
    model = FinancialTransformer(
        num_technical_features=num_tech,
        embedding_dim=embed_dim,
        prediction_horizon=5
    )
    
    # Dummy inputs
    tech_input = torch.randn(batch_size, seq_len, num_tech)
    embed_input = torch.randn(batch_size, seq_len, embed_dim)
    
    # Forward pass
    output = model(tech_input, embed_input)
    
    print(f"Input tech shape: {tech_input.shape}")
    print(f"Input embed shape: {embed_input.shape}")
    print(f"Output shape: {output.shape}")
    
    assert output.shape == (batch_size, 5)
    print("Success: Forward pass completed with correct output shape.")

if __name__ == "__main__":
    try:
        test_transformer_forward()
    except Exception as e:
        print(f"Test failed: {e}")
        sys.exit(1)
