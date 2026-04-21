"""
Pipeline orchestration for the Price Forecasting Service data pipeline.

This module provides pipeline components that coordinate data collection,
processing, storage, and validation workflows.
"""

from typing import Dict, List, Optional, Any
import logging

logger = logging.getLogger(__name__)

__all__ = [
    "TrainingPipeline",
    "InferencePipeline",
    "PipelineStatus",
    "PipelineError",
]

# Pipeline status enumeration
class PipelineStatus:
    """Status of a pipeline execution."""
    PENDING = "pending"
    RUNNING = "running"
    COMPLETED = "completed"
    FAILED = "failed"
    CANCELLED = "cancelled"

# Pipeline error class
class PipelineError(Exception):
    """Custom exception for pipeline errors."""
    
    def __init__(self, message: str, component: str = None, details: Dict = None):
        self.message = message
        self.component = component
        self.details = details or {}
        super().__init__(self.message)