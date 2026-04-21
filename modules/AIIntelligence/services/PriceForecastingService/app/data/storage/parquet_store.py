"""
Parquet data store for Price Forecasting Service.

This module provides storage for data in Parquet format with versioning
and metadata tracking.
"""

import os
import logging
from datetime import datetime, date
from typing import Dict, List, Optional, Any, Union, Tuple
from pathlib import Path
import pandas as pd
import pyarrow as pa
import pyarrow.parquet as pq
import json

from app.core.config import settings

logger = logging.getLogger(__name__)


class ParquetDataStore:
    """
    Store data in Parquet format with versioning and metadata.
    """
    
    def __init__(
        self,
        base_path: Optional[str] = None,
        compression: str = "snappy",
        versioning_enabled: bool = True
    ):
        """
        Initialize parquet data store.
        
        Args:
            base_path: Base path for data storage
            compression: Compression algorithm for Parquet files
            versioning_enabled: Whether to enable versioning
        """
        self.base_path = Path(base_path or settings.DATA_STORAGE_PATH)
        self.compression = compression
        self.versioning_enabled = versioning_enabled
        
        # Create base directory if it doesn't exist
        self.base_path.mkdir(parents=True, exist_ok=True)
        
        # Subdirectories
        self.raw_data_path = self.base_path / "raw"
        self.processed_data_path = self.base_path / "processed"
        self.feature_data_path = self.base_path / "features"
        self.training_data_path = self.base_path / "training"
        self.metadata_path = self.base_path / "metadata"
        
        # Create all subdirectories
        for path in [
            self.raw_data_path, self.processed_data_path,
            self.feature_data_path, self.training_data_path,
            self.metadata_path
        ]:
            path.mkdir(parents=True, exist_ok=True)
        
        logger.info(f"ParquetDataStore initialized at {self.base_path}")
    
    def save_raw_data(
        self,
        symbol: str,
        data: pd.DataFrame,
        data_type: str = "ohlcv",
        version: Optional[str] = None,
        metadata: Optional[Dict] = None
    ) -> str:
        """
        Save raw data to parquet file.
        
        Args:
            symbol: Stock ticker symbol
            data: DataFrame to save
            data_type: Type of data (ohlcv, indicators, sentiment, etc.)
            version: Optional version string (auto-generated if None)
            metadata: Optional metadata to store
            
        Returns:
            Path to saved file
        """
        if data.empty:
            logger.warning(f"Cannot save empty data for {symbol}")
            return ""
        
        # Generate version if not provided
        if version is None and self.versioning_enabled:
            version = datetime.now().strftime("%Y%m%d_%H%M%S")
        elif version is None:
            version = "latest"
        
        # Create file path
        file_path = self.raw_data_path / symbol / data_type / f"{version}.parquet"
        file_path.parent.mkdir(parents=True, exist_ok=True)
        
        # Save data
        data.to_parquet(
            file_path,
            compression=self.compression,
            index=True
        )
        
        # Save metadata if provided
        if metadata:
            metadata_path = file_path.with_suffix(".json")
            with open(metadata_path, 'w') as f:
                json.dump(metadata, f, indent=2)
        
        logger.info(f"Saved raw {data_type} data for {symbol} to {file_path}")
        return str(file_path)
    
    def load_raw_data(
        self,
        symbol: str,
        data_type: str = "ohlcv",
        version: str = "latest"
    ) -> Tuple[pd.DataFrame, Optional[Dict]]:
        """
        Load raw data from parquet file.
        
        Args:
            symbol: Stock ticker symbol
            data_type: Type of data
            version: Version to load
            
        Returns:
            Tuple of (DataFrame, metadata_dict)
        """
        # Find the file
        if version == "latest":
            file_path = self._find_latest_version(symbol, data_type, self.raw_data_path)
        else:
            file_path = self.raw_data_path / symbol / data_type / f"{version}.parquet"
        
        if not file_path.exists():
            logger.warning(f"Data file not found: {file_path}")
            return pd.DataFrame(), None
        
        # Load data
        try:
            df = pd.read_parquet(file_path)
            
            # Load metadata if exists
            metadata_path = file_path.with_suffix(".json")
            metadata = None
            if metadata_path.exists():
                with open(metadata_path, 'r') as f:
                    metadata = json.load(f)
            
            logger.info(f"Loaded raw {data_type} data for {symbol} from {file_path}")
            return df, metadata
            
        except Exception as e:
            logger.error(f"Failed to load data from {file_path}: {e}")
            return pd.DataFrame(), None
    
    def save_features(
        self,
        symbol: str,
        features: pd.DataFrame,
        feature_set: str = "default",
        version: Optional[str] = None,
        metadata: Optional[Dict] = None
    ) -> str:
        """
        Save engineered features to parquet file.
        
        Args:
            symbol: Stock ticker symbol
            features: DataFrame with features
            feature_set: Name of feature set
            version: Optional version string
            metadata: Optional metadata
            
        Returns:
            Path to saved file
        """
        if features.empty:
            logger.warning(f"Cannot save empty features for {symbol}")
            return ""
        
        # Generate version if not provided
        if version is None and self.versioning_enabled:
            version = datetime.now().strftime("%Y%m%d_%H%M%S")
        elif version is None:
            version = "latest"
        
        # Create file path
        file_path = self.feature_data_path / symbol / feature_set / f"{version}.parquet"
        file_path.parent.mkdir(parents=True, exist_ok=True)
        
        # Save features
        features.to_parquet(
            file_path,
            compression=self.compression,
            index=True
        )
        
        # Save metadata
        if metadata:
            metadata_path = file_path.with_suffix(".json")
            with open(metadata_path, 'w') as f:
                json.dump(metadata, f, indent=2)
        
        # Save feature schema
        schema_path = file_path.with_suffix(".schema.json")
        feature_schema = {
            "columns": list(features.columns),
            "dtypes": {col: str(dtype) for col, dtype in features.dtypes.items()},
            "shape": features.shape,
            "feature_count": len(features.columns),
            "sample_count": len(features)
        }
        with open(schema_path, 'w') as f:
            json.dump(feature_schema, f, indent=2)
        
        logger.info(f"Saved features for {symbol} to {file_path} ({len(features.columns)} features)")
        return str(file_path)
    
    def load_features(
        self,
        symbol: str,
        feature_set: str = "default",
        version: str = "latest"
    ) -> Tuple[pd.DataFrame, Optional[Dict]]:
        """
        Load features from parquet file.
        
        Args:
            symbol: Stock ticker symbol
            feature_set: Name of feature set
            version: Version to load
            
        Returns:
            Tuple of (DataFrame, metadata_dict)
        """
        # Find the file
        if version == "latest":
            file_path = self._find_latest_version(symbol, feature_set, self.feature_data_path)
        else:
            file_path = self.feature_data_path / symbol / feature_set / f"{version}.parquet"
        
        if not file_path.exists():
            logger.warning(f"Feature file not found: {file_path}")
            return pd.DataFrame(), None
        
        # Load features
        try:
            df = pd.read_parquet(file_path)
            
            # Load metadata if exists
            metadata_path = file_path.with_suffix(".json")
            metadata = None
            if metadata_path.exists():
                with open(metadata_path, 'r') as f:
                    metadata = json.load(f)
            
            logger.info(f"Loaded features for {symbol} from {file_path}")
            return df, metadata
            
        except Exception as e:
            logger.error(f"Failed to load features from {file_path}: {e}")
            return pd.DataFrame(), None
    
    def save_training_dataset(
        self,
        dataset_name: str,
        X_train: pd.DataFrame,
        y_train: pd.Series,
        X_val: Optional[pd.DataFrame] = None,
        y_val: Optional[pd.Series] = None,
        X_test: Optional[pd.DataFrame] = None,
        y_test: Optional[pd.Series] = None,
        metadata: Optional[Dict] = None
    ) -> Dict[str, str]:
        """
        Save training dataset to parquet files.
        
        Args:
            dataset_name: Name of the dataset
            X_train: Training features
            y_train: Training labels
            X_val: Validation features
            y_val: Validation labels
            X_test: Test features
            y_test: Test labels
            metadata: Dataset metadata
            
        Returns:
            Dictionary of saved file paths
        """
        version = datetime.now().strftime("%Y%m%d_%H%M%S")
        dataset_path = self.training_data_path / dataset_name / version
        dataset_path.mkdir(parents=True, exist_ok=True)
        
        file_paths = {}
        
        # Save training data
        X_train_path = dataset_path / "X_train.parquet"
        y_train_path = dataset_path / "y_train.parquet"
        
        X_train.to_parquet(X_train_path, compression=self.compression, index=True)
        y_train.to_frame().to_parquet(y_train_path, compression=self.compression, index=True)
        
        file_paths["X_train"] = str(X_train_path)
        file_paths["y_train"] = str(y_train_path)
        
        # Save validation data if provided
        if X_val is not None and y_val is not None:
            X_val_path = dataset_path / "X_val.parquet"
            y_val_path = dataset_path / "y_val.parquet"
            
            X_val.to_parquet(X_val_path, compression=self.compression, index=True)
            y_val.to_frame().to_parquet(y_val_path, compression=self.compression, index=True)
            
            file_paths["X_val"] = str(X_val_path)
            file_paths["y_val"] = str(y_val_path)
        
        # Save test data if provided
        if X_test is not None and y_test is not None:
            X_test_path = dataset_path / "X_test.parquet"
            y_test_path = dataset_path / "y_test.parquet"
            
            X_test.to_parquet(X_test_path, compression=self.compression, index=True)
            y_test.to_frame().to_parquet(y_test_path, compression=self.compression, index=True)
            
            file_paths["X_test"] = str(X_test_path)
            file_paths["y_test"] = str(y_test_path)
        
        # Save metadata
        if metadata is None:
            metadata = {}
        
        metadata.update({
            "created_at": datetime.now().isoformat(),
            "dataset_name": dataset_name,
            "version": version,
            "X_train_shape": X_train.shape,
            "y_train_shape": y_train.shape,
        })
        
        metadata_path = dataset_path / "metadata.json"
        with open(metadata_path, 'w') as f:
            json.dump(metadata, f, indent=2)
        
        file_paths["metadata"] = str(metadata_path)
        
        logger.info(f"Saved training dataset {dataset_name} to {dataset_path}")
        return file_paths
    
    def load_training_dataset(
        self,
        dataset_name: str,
        version: str = "latest"
    ) -> Dict[str, Any]:
        """
        Load training dataset from parquet files.
        
        Args:
            dataset_name: Name of the dataset
            version: Version to load
            
        Returns:
            Dictionary with dataset components
        """
        # Find the dataset directory
        if version == "latest":
            dataset_dir = self._find_latest_dataset(dataset_name)
        else:
            dataset_dir = self.training_data_path / dataset_name / version
        
        if not dataset_dir.exists():
            logger.warning(f"Dataset directory not found: {dataset_dir}")
            return {}
        
        result = {}
        
        # Load training data
        X_train_path = dataset_dir / "X_train.parquet"
        y_train_path = dataset_dir / "y_train.parquet"
        
        if X_train_path.exists():
            result["X_train"] = pd.read_parquet(X_train_path)
        if y_train_path.exists():
            result["y_train"] = pd.read_parquet(y_train_path).iloc[:, 0]
        
        # Load validation data
        X_val_path = dataset_dir / "X_val.parquet"
        y_val_path = dataset_dir / "y_val.parquet"
        
        if X_val_path.exists():
            result["X_val"] = pd.read_parquet(X_val_path)
        if y_val_path.exists():
            result["y_val"] = pd.read_parquet(y_val_path).iloc[:, 0]
        
        # Load test data
        X_test_path = dataset_dir / "X_test.parquet"
        y_test_path = dataset_dir / "y_test.parquet"
        
        if X_test_path.exists():
            result["X_test"] = pd.read_parquet(X_test_path)
        if y_test_path.exists():
            result["y_test"] = pd.read_parquet(y_test_path).iloc[:, 0]
        
        # Load metadata
        metadata_path = dataset_dir / "metadata.json"
        if metadata_path.exists():
            with open(metadata_path, 'r') as f:
                result["metadata"] = json.load(f)
        
        logger.info(f"Loaded training dataset {dataset_name} from {dataset_dir}")
        return result
    
    def list_available_data(
        self,
        data_type: str = "raw",
        symbol: Optional[str] = None
    ) -> List[Dict[str, Any]]:
        """
        List available data in the store.
        
        Args:
            data_type: Type of data (raw, features, training)
            symbol: Optional symbol to filter by
            
        Returns:
            List of data information dictionaries
        """
        if data_type == "raw":
            base_path = self.raw_data_path
        elif data_type == "features":
            base_path = self.feature_data_path
        elif data_type == "training":
            base_path = self.training_data_path
        else:
            logger.error(f"Unknown data type: {data_type}")
            return []
        
        data_list = []
        
        # Walk through directory structure
        for item in base_path.rglob("*"):
            if item.is_file() and item.suffix == ".parquet":
                # Extract information from path
                rel_path = item.relative_to(base_path)
                parts = rel_path.parts
                
                if len(parts) >= 3:  # symbol/type/version.parquet
                    info = {
                        "symbol": parts[0],
                        "data_type": parts[1],
                        "version": item.stem,
                        "path": str(item),
                        "size": item.stat().st_size,
                        "modified": datetime.fromtimestamp(item.stat().st_mtime).isoformat()
                    }
                    
                    # Apply symbol filter if provided
                    if symbol is None or info["symbol"] == symbol:
                        data_list.append(info)
        
        return data_list
    
    def _find_latest_version(
        self,
        symbol: str,
        data_type: str,
        base_path: Path
    ) -> Path:
        """Find the latest version of a data file."""
        type_path = base_path / symbol / data_type
        
        if not type_path.exists():
            return Path()
        
        # Get all parquet files
        parquet_files = list(type_path.glob("*.parquet"))
        if not parquet_files:
            return Path()
        
        # Sort by modification time (newest first)
        latest_file = max(parquet_files, key=lambda f: f.stat().st_mtime)
        return latest_file
    
    def _find_latest_dataset(self, dataset_name: str) -> Path:
        """Find the latest version of a training dataset."""
        dataset_base = self.training_data_path / dataset_name
        
        if not dataset_base.exists():
            return Path()
        
        # Get all version directories
        version_dirs = [d for d in dataset_base.iterdir() if d.is_dir()]
        if not version_dirs:
            return Path()
        
        # Sort by directory name (assuming timestamp format)
        latest_dir = max(version_dirs)
        return latest_dir
    
    def cleanup_old_versions(
        self,
        max_versions: int = 10,
        older_than_days: Optional[int] = None
    ):
        """
        Cleanup old versions of data files.
        
        Args:
            max_versions: Maximum number of versions to keep per symbol/type
            older_than_days: Remove versions older than this many days
        """
        for data_type in ["raw", "features"]:
            if data_type == "raw":
                base_path = self.raw_data_path
            else:
                base_path = self.feature_data_path
            
            # Walk through all symbol directories
            for symbol_dir in base_path.iterdir():
                if not symbol_dir.is_dir():
                    continue
                
                for type_dir in symbol_dir.iterdir():
                    if not type_dir.is_dir():
                        continue
                    
                    # Get all parquet files
                    parquet_files = list(type_dir.glob("*.parquet"))
                    if len(parquet_files) <= max_versions:
                        continue
                    
                    # Sort by modification time (oldest first)
                    parquet_files.sort(key=lambda f: f.stat().st_mtime)
                    
                    # Keep only the newest max_versions
                    files_to_delete = parquet_files[:-max_versions]
                    
                    # Apply age filter if specified
                    if older_than_days is not None:
                        cutoff_time = datetime.now().timestamp() - (older_than_days * 86400)
                        files_to_delete = [
                            f for f in files_to_delete
                            if f.stat().st_mtime < cutoff_time
                        ]
                    
                    # Delete files
                    for file_path in files_to_delete:
                        # Delete metadata file if exists
                        metadata_path = file_path.with_suffix(".json")
                        if metadata_path.exists():
                            metadata_path.unlink()
                        
                        # Delete schema file if exists
                        schema_path = file_path.with_suffix(".schema.json")
                        if schema_path.exists():
                            schema_path.unlink()
                        
                        # Delete parquet file
                        file_path.unlink()
                        logger.debug(f"Deleted old version: {file_path}")
        
        logger.info(f"Cleanup completed: kept max {max_versions} versions per symbol/type")
    
    def get_storage_stats(self) -> Dict[str, Any]:
        """Get storage statistics."""
        stats = {
            "total_size_bytes": 0,
            "file_count": 0,
            "by_type": {},
            "by_symbol": {}
        }
        
        # Walk through all files
        for root, dirs, files in os.walk(self.base_path):
            for file in files:
                if file.endswith(".parquet") or file.endswith(".json"):
                    file_path = Path(root) / file
                    file_size = file_path.stat().st_size
                    
                    stats["total_size_bytes"] += file_size
                    stats["file_count"] += 1
        
        # Convert size to human readable format
        size_gb = stats["total_size_bytes"] / (1024 ** 3)
        stats["total_size_gb"] = round(size_gb, 2)
        
        return stats