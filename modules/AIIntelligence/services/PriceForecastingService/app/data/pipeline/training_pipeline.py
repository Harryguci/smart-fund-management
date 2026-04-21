"""
Training pipeline for the Price Forecasting Service.

This module orchestrates the complete training data pipeline:
1. Data collection (market data, sentiment data, fundamental data)
2. Feature engineering (technical indicators, statistical features)
3. Data storage (Parquet files with versioning)
4. Data quality validation (missing values, outliers, consistency)
5. Training dataset creation (train/validation/test splits)

The pipeline supports batch processing for model training and
incremental updates for continuous learning.
"""

import asyncio
import logging
from datetime import datetime, timedelta
from typing import Dict, List, Optional, Any, Tuple, Union
import pandas as pd
import numpy as np
from pathlib import Path

from app.data.collectors.market_data import MarketDataCollector
from app.data.processors.feature_engineer import FeatureEngineer
from app.data.storage.parquet_store import ParquetDataStore
from app.data.validation.data_quality import DataQualityChecker
from app.core.config import settings

from . import PipelineStatus, PipelineError

logger = logging.getLogger(__name__)


class TrainingPipeline:
    """
    Orchestrates the complete training data pipeline.
    
    This class coordinates data collection, feature engineering,
    storage, and validation workflows for training ML models.
    """
    
    def __init__(
        self,
        data_collector: Optional[MarketDataCollector] = None,
        feature_engineer: Optional[FeatureEngineer] = None,
        data_store: Optional[ParquetDataStore] = None,
        quality_checker: Optional[DataQualityChecker] = None,
        enable_parallel_collection: bool = True,
        max_workers: int = 5
    ):
        """
        Initialize training pipeline.
        
        Args:
            data_collector: Market data collector instance
            feature_engineer: Feature engineering instance
            data_store: Data storage instance
            quality_checker: Data quality checker instance
            enable_parallel_collection: Whether to collect data in parallel for multiple symbols
            max_workers: Maximum number of parallel workers for data collection
        """
        self.data_collector = data_collector or MarketDataCollector()
        self.feature_engineer = feature_engineer or FeatureEngineer()
        self.data_store = data_store or ParquetDataStore()
        self.quality_checker = quality_checker or DataQualityChecker()
        
        self.enable_parallel_collection = enable_parallel_collection
        self.max_workers = max_workers
        
        # Pipeline state
        self.status = PipelineStatus.PENDING
        self.current_step = None
        self.progress = 0.0
        self.error = None
        self.results = {}
        self.metrics = {}
        
        logger.info("TrainingPipeline initialized")
    
    async def run(
        self,
        symbols: List[str],
        start_date: Union[str, datetime],
        end_date: Union[str, datetime],
        interval: str = "1d",
        output_dir: Optional[str] = None,
        save_raw_data: bool = True,
        save_features: bool = True,
        save_training_dataset: bool = True,
        validation_split: Tuple[float, float, float] = (0.7, 0.15, 0.15),
        run_quality_checks: bool = True
    ) -> Dict[str, Any]:
        """
        Run the complete training pipeline for multiple symbols.
        
        Args:
            symbols: List of stock ticker symbols
            start_date: Start date for data collection
            end_date: End date for data collection
            interval: Data interval (1d, 1h, 1w, 1m)
            output_dir: Directory to save output files
            save_raw_data: Whether to save raw collected data
            save_features: Whether to save engineered features
            save_training_dataset: Whether to create and save training datasets
            validation_split: Tuple of (train, validation, test) splits
            run_quality_checks: Whether to run data quality checks
            
        Returns:
            Dictionary with pipeline results and metrics
        """
        try:
            self.status = PipelineStatus.RUNNING
            self.progress = 0.0
            self.error = None
            self.results = {}
            self.metrics = {}
            
            logger.info(f"Starting training pipeline for {len(symbols)} symbols: {symbols}")
            
            # Convert date strings to datetime if needed
            if isinstance(start_date, str):
                start_date = datetime.fromisoformat(start_date.replace('Z', '+00:00'))
            if isinstance(end_date, str):
                end_date = datetime.fromisoformat(end_date.replace('Z', '+00:00'))
            
            # Step 1: Data Collection
            self.current_step = "data_collection"
            logger.info(f"Step 1: Collecting data for {len(symbols)} symbols")
            
            if self.enable_parallel_collection and len(symbols) > 1:
                raw_data_dict = await self._collect_data_parallel(
                    symbols, start_date, end_date, interval
                )
            else:
                raw_data_dict = await self._collect_data_sequential(
                    symbols, start_date, end_date, interval
                )
            
            self.progress = 0.25
            logger.info(f"Data collection completed: {len(raw_data_dict)} symbols")
            
            # Step 2: Save raw data if requested
            if save_raw_data:
                self.current_step = "save_raw_data"
                logger.info("Step 2: Saving raw data")
                
                raw_data_paths = {}
                for symbol, raw_df in raw_data_dict.items():
                    if not raw_df.empty:
                        file_path = self.data_store.save_raw_data(
                            symbol=symbol,
                            data=raw_df,
                            data_type="ohlcv",
                            metadata={
                                "collection_time": datetime.utcnow().isoformat(),
                                "start_date": start_date.isoformat(),
                                "end_date": end_date.isoformat(),
                                "interval": interval
                            }
                        )
                        raw_data_paths[symbol] = file_path
                        logger.debug(f"Saved raw data for {symbol}: {file_path}")
                
                self.results["raw_data_paths"] = raw_data_paths
                self.progress = 0.35
            
            # Step 3: Feature Engineering
            self.current_step = "feature_engineering"
            logger.info("Step 3: Engineering features")
            
            feature_data_dict = {}
            for symbol, raw_df in raw_data_dict.items():
                if not raw_df.empty:
                    logger.debug(f"Engineering features for {symbol}")
                    features_df = self.feature_engineer.process(raw_df)
                    feature_data_dict[symbol] = features_df
            
            self.progress = 0.5
            logger.info(f"Feature engineering completed: {len(feature_data_dict)} symbols")
            
            # Step 4: Save features if requested
            if save_features:
                self.current_step = "save_features"
                logger.info("Step 4: Saving engineered features")
                
                feature_paths = {}
                for symbol, features_df in feature_data_dict.items():
                    if not features_df.empty:
                        file_path = self.data_store.save_feature_data(
                            symbol=symbol,
                            data=features_df,
                            feature_type="comprehensive",
                            metadata={
                                "engineering_time": datetime.utcnow().isoformat(),
                                "feature_count": len(features_df.columns),
                                "row_count": len(features_df)
                            }
                        )
                        feature_paths[symbol] = file_path
                        logger.debug(f"Saved features for {symbol}: {file_path}")
                
                self.results["feature_paths"] = feature_paths
                self.progress = 0.6
            
            # Step 5: Data Quality Validation
            if run_quality_checks:
                self.current_step = "data_validation"
                logger.info("Step 5: Running data quality checks")
                
                quality_reports = {}
                for symbol, features_df in feature_data_dict.items():
                    if not features_df.empty:
                        logger.debug(f"Validating data quality for {symbol}")
                        quality_report = self.quality_checker.check_dataframe(features_df)
                        quality_reports[symbol] = quality_report
                        
                        # Check if data is suitable for training
                        is_valid = self.quality_checker.validate_for_training(features_df)
                        if not is_valid:
                            logger.warning(f"Data for {symbol} may not be suitable for training")
                
                self.results["quality_reports"] = quality_reports
                self.progress = 0.7
                logger.info("Data quality validation completed")
            
            # Step 6: Create Training Datasets
            if save_training_dataset and feature_data_dict:
                self.current_step = "create_training_dataset"
                logger.info("Step 6: Creating training datasets")
                
                # Combine features from all symbols
                all_features = []
                symbol_labels = []
                
                for symbol, features_df in feature_data_dict.items():
                    if not features_df.empty and len(features_df) > 100:  # Minimum data points
                        all_features.append(features_df)
                        # Add symbol as a feature column
                        features_with_symbol = features_df.copy()
                        features_with_symbol['symbol'] = symbol
                        symbol_labels.extend([symbol] * len(features_df))
                
                if all_features:
                    combined_df = pd.concat(all_features, axis=0, ignore_index=False)
                    combined_df = combined_df.sort_index()
                    
                    # Create train/validation/test splits
                    train_df, val_df, test_df = self._create_train_test_split(
                        combined_df, validation_split
                    )
                    
                    # Save training datasets
                    dataset_paths = self.data_store.save_training_dataset(
                        train_data=train_df,
                        val_data=val_df,
                        test_data=test_df,
                        dataset_name=f"price_forecast_{datetime.now().strftime('%Y%m%d')}",
                        metadata={
                            "symbols": symbols,
                            "start_date": start_date.isoformat(),
                            "end_date": end_date.isoformat(),
                            "train_size": len(train_df),
                            "val_size": len(val_df),
                            "test_size": len(test_df),
                            "total_size": len(combined_df),
                            "feature_count": len(combined_df.columns)
                        }
                    )
                    
                    self.results["dataset_paths"] = dataset_paths
                    self.results["dataset_stats"] = {
                        "train_size": len(train_df),
                        "val_size": len(val_df),
                        "test_size": len(test_df),
                        "total_size": len(combined_df),
                        "feature_count": len(combined_df.columns)
                    }
                    
                    logger.info(f"Created training dataset: {len(train_df)} train, {len(val_df)} val, {len(test_df)} test samples")
                
                self.progress = 0.9
            
            # Step 7: Generate Metrics and Finalize
            self.current_step = "finalize"
            logger.info("Step 7: Finalizing pipeline")
            
            # Calculate pipeline metrics
            self.metrics = self._calculate_pipeline_metrics(raw_data_dict, feature_data_dict)
            
            # Update status
            self.status = PipelineStatus.COMPLETED
            self.progress = 1.0
            
            logger.info(f"Training pipeline completed successfully")
            return {
                "status": self.status,
                "results": self.results,
                "metrics": self.metrics,
                "error": None
            }
            
        except Exception as e:
            self.status = PipelineStatus.FAILED
            self.error = str(e)
            logger.error(f"Training pipeline failed at step {self.current_step}: {e}")
            
            raise PipelineError(
                message=f"Pipeline failed at step {self.current_step}: {str(e)}",
                component=self.current_step,
                details={"error": str(e), "traceback": self._get_traceback()}
            )
    
    async def _collect_data_sequential(
        self,
        symbols: List[str],
        start_date: datetime,
        end_date: datetime,
        interval: str
    ) -> Dict[str, pd.DataFrame]:
        """Collect data sequentially for multiple symbols."""
        raw_data_dict = {}
        
        for i, symbol in enumerate(symbols):
            try:
                logger.info(f"Collecting data for {symbol} ({i+1}/{len(symbols)})")
                raw_df = await self.data_collector.collect_historical_data(
                    symbol=symbol,
                    start_date=start_date,
                    end_date=end_date,
                    interval=interval,
                    include_volume=True,
                    include_adjusted=True
                )
                
                if raw_df.empty:
                    logger.warning(f"No data collected for {symbol}")
                else:
                    raw_data_dict[symbol] = raw_df
                    logger.info(f"Collected {len(raw_df)} rows for {symbol}")
                    
            except Exception as e:
                logger.error(f"Failed to collect data for {symbol}: {e}")
                # Continue with other symbols
        
        return raw_data_dict
    
    async def _collect_data_parallel(
        self,
        symbols: List[str],
        start_date: datetime,
        end_date: datetime,
        interval: str
    ) -> Dict[str, pd.DataFrame]:
        """Collect data in parallel for multiple symbols."""
        raw_data_dict = {}
        
        # Create semaphore to limit concurrent requests
        semaphore = asyncio.Semaphore(self.max_workers)
        
        async def collect_symbol(symbol: str) -> Tuple[str, Optional[pd.DataFrame]]:
            """Collect data for a single symbol."""
            async with semaphore:
                try:
                    logger.debug(f"Collecting data for {symbol}")
                    raw_df = await self.data_collector.collect_historical_data(
                        symbol=symbol,
                        start_date=start_date,
                        end_date=end_date,
                        interval=interval,
                        include_volume=True,
                        include_adjusted=True
                    )
                    
                    if raw_df.empty:
                        logger.warning(f"No data collected for {symbol}")
                        return symbol, None
                    else:
                        logger.debug(f"Collected {len(raw_df)} rows for {symbol}")
                        return symbol, raw_df
                        
                except Exception as e:
                    logger.error(f"Failed to collect data for {symbol}: {e}")
                    return symbol, None
        
        # Create tasks for all symbols
        tasks = [collect_symbol(symbol) for symbol in symbols]
        
        # Run tasks concurrently
        results = await asyncio.gather(*tasks, return_exceptions=True)
        
        # Process results
        for result in results:
            if isinstance(result, Exception):
                logger.error(f"Task failed with exception: {result}")
                continue
                
            symbol, raw_df = result
            if raw_df is not None:
                raw_data_dict[symbol] = raw_df
        
        return raw_data_dict
    
    def _create_train_test_split(
        self,
        data_df: pd.DataFrame,
        split_ratios: Tuple[float, float, float]
    ) -> Tuple[pd.DataFrame, pd.DataFrame, pd.DataFrame]:
        """
        Create time-series aware train/validation/test splits.
        
        For time series data, we split sequentially to avoid lookahead bias.
        """
        # Ensure split ratios sum to 1
        train_ratio, val_ratio, test_ratio = split_ratios
        total_ratio = train_ratio + val_ratio + test_ratio
        if abs(total_ratio - 1.0) > 0.001:
            # Normalize ratios
            train_ratio /= total_ratio
            val_ratio /= total_ratio
            test_ratio /= total_ratio
        
        # Sort by index (timestamp)
        data_df = data_df.sort_index()
        
        # Calculate split indices
        n_samples = len(data_df)
        train_end = int(n_samples * train_ratio)
        val_end = train_end + int(n_samples * val_ratio)
        
        # Split data
        train_df = data_df.iloc[:train_end]
        val_df = data_df.iloc[train_end:val_end]
        test_df = data_df.iloc[val_end:]
        
        return train_df, val_df, test_df
    
    def _calculate_pipeline_metrics(
        self,
        raw_data_dict: Dict[str, pd.DataFrame],
        feature_data_dict: Dict[str, pd.DataFrame]
    ) -> Dict[str, Any]:
        """Calculate pipeline execution metrics."""
        metrics = {
            "symbol_count": len(raw_data_dict),
            "total_raw_rows": 0,
            "total_feature_rows": 0,
            "avg_raw_rows_per_symbol": 0,
            "avg_feature_rows_per_symbol": 0,
            "feature_count": 0,
            "success_rate": 0
        }
        
        # Calculate raw data metrics
        raw_row_counts = []
        for symbol, raw_df in raw_data_dict.items():
            if not raw_df.empty:
                raw_row_counts.append(len(raw_df))
        
        # Calculate feature data metrics
        feature_row_counts = []
        feature_counts = []
        for symbol, features_df in feature_data_dict.items():
            if not features_df.empty:
                feature_row_counts.append(len(features_df))
                feature_counts.append(len(features_df.columns))
        
        # Populate metrics
        if raw_row_counts:
            metrics["total_raw_rows"] = sum(raw_row_counts)
            metrics["avg_raw_rows_per_symbol"] = sum(raw_row_counts) / len(raw_row_counts)
        
        if feature_row_counts:
            metrics["total_feature_rows"] = sum(feature_row_counts)
            metrics["avg_feature_rows_per_symbol"] = sum(feature_row_counts) / len(feature_row_counts)
            metrics["feature_count"] = sum(feature_counts) / len(feature_counts) if feature_counts else 0
        
        # Calculate success rate
        total_symbols = len(raw_data_dict)
        successful_symbols = len([df for df in raw_data_dict.values() if not df.empty])
        if total_symbols > 0:
            metrics["success_rate"] = successful_symbols / total_symbols
        
        return metrics
    
    def _get_traceback(self) -> str:
        """Get traceback for current exception."""
        import traceback
        return traceback.format_exc()
    
    def get_status(self) -> Dict[str, Any]:
        """Get current pipeline status."""
        return {
            "status": self.status,
            "current_step": self.current_step,
            "progress": self.progress,
            "error": self.error,
            "metrics": self.metrics
        }
    
    def reset(self):
        """Reset pipeline state."""
        self.status = PipelineStatus.PENDING
        self.current_step = None
        self.progress = 0.0
        self.error = None
        self.results = {}
        self.metrics = {}
        logger.info("TrainingPipeline reset")
    
    async def close(self):
        """Close pipeline and cleanup resources."""
        await self.data_collector.close()
        self.reset()
        logger.info("TrainingPipeline closed")