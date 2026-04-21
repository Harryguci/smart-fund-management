"""
Data processing components for the Price Forecasting Service.

This module provides processors for:
1. Feature engineering (technical indicators, statistical features)
2. Data preprocessing (normalization, scaling, imputation)
3. Time-series transformations (lag features, rolling windows)
4. Target variable creation (returns, volatility, directional labels)
"""

from typing import Dict, List, Optional, Tuple, Any
import logging

logger = logging.getLogger(__name__)

__all__ = [
    "FeatureEngineer",
    "TechnicalIndicatorProcessor", 
    "TimeFeatureProcessor",
    "StatisticalFeatureProcessor",
    "DataPreprocessor",
    "TargetVariableProcessor",
]