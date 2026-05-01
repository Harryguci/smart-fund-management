import torch
import numpy as np
from torch.utils.data import Dataset
from typing import List, Dict, Any, Tuple

class MultiModalFinancialDataset(Dataset):
    """
    Dataset for multi-modal financial data (Technical + Embeddings).
    """
    def __init__(
        self, 
        features_list: List[Dict[str, Any]], 
        window_size: int = 60,
        prediction_horizon: int = 5,
        target_col: str = 'rsi14' # For demonstration, in real use this would be the price return
    ):
        self.window_size = window_size
        self.prediction_horizon = prediction_horizon
        
        # Prepare data arrays
        self.tech_data = []
        self.embed_data = []
        self.targets = []
        
        # In a real scenario, we would calculate 'target' as the price change N days ahead.
        # For now, let's assume the features_list contains historical data.
        
        # Extract features into numpy arrays for faster indexing
        all_tech = []
        all_embeds = []
        
        for feat in features_list:
            # Technical features (RSI, MACD, Sentiment)
            tech = [
                float(feat.get('rsi14') or 0),
                float(feat.get('macd') or 0),
                float(feat.get('macd_signal') or 0),
                float(feat.get('macd_hist') or 0),
                float(feat.get('sentiment_score') or 0),
                float(feat.get('sentiment_count') or 0)
            ]
            all_tech.append(tech)
            
            # Embeddings (1024-dim)
            embed = feat.get('embedding')
            if embed is None:
                embed = np.zeros(1024)
            else:
                embed = np.array(embed)
            all_embeds.append(embed)
            
        all_tech = np.array(all_tech)
        all_embeds = np.array(all_embeds)
        
        # Create windows
        # Note: We need window_size + prediction_horizon samples to create one (X, y) pair
        # unless targets are provided separately.
        num_samples = len(all_tech)
        
        for i in range(num_samples - window_size - prediction_horizon + 1):
            # Window of technical data
            window_tech = all_tech[i : i + window_size]
            # Window of embeddings
            window_embed = all_embeds[i : i + window_size]
            
            # Target (e.g., the RSI 5 days after the window ends)
            # Real implementation would use future price return
            target = all_tech[i + window_size : i + window_size + prediction_horizon, 0] # Using RSI as dummy target
            
            self.tech_data.append(torch.FloatTensor(window_tech))
            self.embed_data.append(torch.FloatTensor(window_embed))
            self.targets.append(torch.FloatTensor(target))

    def __len__(self):
        return len(self.tech_data)

    def __getitem__(self, idx) -> Tuple[torch.Tensor, torch.Tensor, torch.Tensor]:
        return self.tech_data[idx], self.embed_data[idx], self.targets[idx]
