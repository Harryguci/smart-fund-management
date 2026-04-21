#!/usr/bin/env python3
"""
Test script for the Training Data Pipeline implementation.

This script tests:
1. Individual pipeline components (collectors, processors, storage, validation)
2. Integration between components
3. Complete pipeline orchestration with mock data
"""

import asyncio
import sys
import os
import pandas as pd
import numpy as np
from datetime import datetime, timedelta
from typing import Dict, List, Optional
from pathlib import Path
import tempfile
import shutil
import logging

# Add the app directory to Python path
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

# Configure logging for tests
logging.basicConfig(level=logging.INFO, format='%(asctime)s - %(name)s - %(levelname)s - %(message)s')
logger = logging.getLogger(__name__)


class MockMarketDataClient:
    """Mock MarketDataClient for testing."""
    
    async def get_historical_data(self, symbol: str, days: int, limit: Optional[int] = None) -> List[Dict]:
        """Generate mock historical data."""
        # Generate synthetic OHLCV data
        base_price = 100.0
        volatility = 0.02
        trend = 0.0005
        
        data = []
        for i in range(days):
            date = datetime.now() - timedelta(days=days - i)
            # Random walk with trend
            if i == 0:
                price = base_price
            else:
                prev_price = data[-1]["close"]
                price = prev_price * (1 + np.random.normal(trend, volatility))
            
            # Generate OHLC from close price
            high = price * (1 + np.random.uniform(0, 0.02))
            low = price * (1 - np.random.uniform(0, 0.02))
            open_price = (high + low) / 2 * (1 + np.random.uniform(-0.01, 0.01))
            close = price
            volume = np.random.randint(1000000, 10000000)
            
            data.append({
                "date": date.isoformat(),
                "open": open_price,
                "high": high,
                "low": low,
                "close": close,
                "volume": volume,
                "symbol": symbol
            })
        
        return data
    
    async def close(self):
        """Close client."""
        pass


def test_market_data_collector():
    """Test MarketDataCollector with mock client."""
    print("\n=== Testing MarketDataCollector ===")
    
    try:
        from app.data.collectors.market_data import MarketDataCollector
        
        # Create mock client
        mock_client = MockMarketDataClient()
        
        # Create collector with mock client
        collector = MarketDataCollector(market_data_client=mock_client, cache_enabled=False)
        
        # Test data collection
        start_date = datetime.now() - timedelta(days=30)
        end_date = datetime.now()
        
        async def run_test():
            data = await collector.collect_historical_data(
                symbol="AAPL",
                start_date=start_date,
                end_date=end_date,
                interval="1d"
            )
            
            # Check results
            assert not data.empty, "Data should not be empty"
            assert len(data) > 0, "Should have collected some data"
            assert "open" in data.columns, "Should have open price column"
            assert "high" in data.columns, "Should have high price column"
            assert "low" in data.columns, "Should have low price column"
            assert "close" in data.columns, "Should have close price column"
            assert "volume" in data.columns, "Should have volume column"
            
            print(f"✓ Collected {len(data)} rows of mock data")
            print(f"  Columns: {list(data.columns)}")
            print(f"  Date range: {data.index.min()} to {data.index.max()}")
            
            return data
        
        # Run async test
        data = asyncio.run(run_test())
        
        # Test technical indicators
        indicators = collector.collect_technical_indicators(data, indicators=['sma_20', 'rsi_14', 'macd'])
        assert not indicators.empty, "Technical indicators should not be empty"
        print(f"✓ Generated {len(indicators.columns)} technical indicators")
        
        # Close collector
        asyncio.run(collector.close())
        return True
        
    except Exception as e:
        print(f"✗ MarketDataCollector test failed: {e}")
        import traceback
        traceback.print_exc()
        return False


def test_feature_engineer():
    """Test FeatureEngineer."""
    print("\n=== Testing FeatureEngineer ===")
    
    try:
        from app.data.processors.feature_engineer import FeatureEngineer
        
        # Create sample data
        dates = pd.date_range(start='2023-01-01', end='2023-03-01', freq='D')
        np.random.seed(42)
        
        data = pd.DataFrame({
            'open': 100 + np.random.randn(len(dates)) * 5,
            'high': 105 + np.random.randn(len(dates)) * 3,
            'low': 95 + np.random.randn(len(dates)) * 3,
            'close': 100 + np.random.randn(len(dates)) * 4,
            'volume': 1000000 + np.random.randn(len(dates)) * 200000
        }, index=dates)
        
        # Create feature engineer
        engineer = FeatureEngineer(
            include_technical_indicators=True,
            include_statistical_features=True,
            include_time_features=True,
            include_lag_features=True,
            max_lag=5
        )
        
        # Process features
        features = engineer.process(data)
        
        # Check results
        assert not features.empty, "Features should not be empty"
        assert len(features.columns) > len(data.columns), "Should have more features than input columns"
        assert "returns_1d" in features.columns, "Should have daily returns"
        assert "volatility_20d" in features.columns, "Should have volatility feature"
        
        # Check for technical indicators
        technical_cols = [col for col in features.columns if any(x in col for x in ['sma', 'ema', 'rsi', 'macd'])]
        assert len(technical_cols) > 0, "Should have technical indicators"
        
        # Check for time features
        time_cols = [col for col in features.columns if any(x in col for x in ['day_of_week', 'month', 'quarter'])]
        assert len(time_cols) > 0, "Should have time features"
        
        # Check for lag features
        lag_cols = [col for col in features.columns if 'lag_' in col]
        assert len(lag_cols) > 0, "Should have lag features"
        
        print(f"✓ Generated {len(features.columns)} features from {len(data.columns)} input columns")
        print(f"  Input columns: {list(data.columns)}")
        print(f"  Sample feature columns: {list(features.columns)[:10]}...")
        
        return True
        
    except Exception as e:
        print(f"✗ FeatureEngineer test failed: {e}")
        import traceback
        traceback.print_exc()
        return False


def test_parquet_data_store():
    """Test ParquetDataStore."""
    print("\n=== Testing ParquetDataStore ===")
    
    try:
        from app.data.storage.parquet_store import ParquetDataStore
        
        # Create temporary directory for testing
        with tempfile.TemporaryDirectory() as temp_dir:
            # Create data store
            store = ParquetDataStore(base_path=temp_dir, versioning_enabled=True)
            
            # Create sample data
            dates = pd.date_range(start='2023-01-01', end='2023-01-10', freq='D')
            data = pd.DataFrame({
                'open': range(100, 110),
                'high': range(105, 115),
                'low': range(95, 105),
                'close': range(102, 112),
                'volume': range(1000000, 1000010)
            }, index=dates)
            
            # Test saving raw data
            raw_path = store.save_raw_data(
                symbol="AAPL",
                data=data,
                data_type="ohlcv",
                metadata={"test": "metadata"}
            )
            
            assert raw_path, "Should return file path"
            assert Path(raw_path).exists(), "File should exist"
            print(f"✓ Saved raw data to: {raw_path}")
            
            # Test loading raw data
            loaded_data = store.load_raw_data(symbol="AAPL", data_type="ohlcv", version="latest")
            assert not loaded_data.empty, "Loaded data should not be empty"
            assert len(loaded_data) == len(data), "Should load all data"
            print(f"✓ Loaded {len(loaded_data)} rows from storage")
            
            # Test saving feature data
            feature_path = store.save_feature_data(
                symbol="AAPL",
                data=data.assign(feature1=range(10), feature2=range(10, 20)),
                feature_type="technical",
                metadata={"feature_count": 7}
            )
            
            assert feature_path, "Should return feature file path"
            assert Path(feature_path).exists(), "Feature file should exist"
            print(f"✓ Saved feature data to: {feature_path}")
            
            # Test saving training dataset
            train_data = data.iloc[:7]
            val_data = data.iloc[7:9]
            test_data = data.iloc[9:]
            
            dataset_paths = store.save_training_dataset(
                train_data=train_data,
                val_data=val_data,
                test_data=test_data,
                dataset_name="test_dataset",
                metadata={"train_size": len(train_data), "test_size": len(test_data)}
            )
            
            assert dataset_paths, "Should return dataset paths"
            assert "train" in dataset_paths, "Should have train dataset path"
            assert "test" in dataset_paths, "Should have test dataset path"
            print(f"✓ Saved training dataset with {len(train_data)} train, {len(val_data)} val, {len(test_data)} test samples")
            
            # Test storage stats
            stats = store.get_storage_stats()
            assert stats["file_count"] > 0, "Should have some files"
            print(f"✓ Storage stats: {stats['file_count']} files, {stats['total_size_gb']:.4f} GB")
            
            # Test cleanup
            store.cleanup_old_versions(max_versions=1)
            print("✓ Cleanup completed")
            
            return True
            
    except Exception as e:
        print(f"✗ ParquetDataStore test failed: {e}")
        import traceback
        traceback.print_exc()
        return False


def test_data_quality_checker():
    """Test DataQualityChecker."""
    print("\n=== Testing DataQualityChecker ===")
    
    try:
        from app.data.validation.data_quality import DataQualityChecker
        
        # Create checker
        checker = DataQualityChecker()
        
        # Create test data with some issues
        dates = pd.date_range(start='2023-01-01', end='2023-01-20', freq='D')
        np.random.seed(42)
        
        # Create data with:
        # - Some missing values
        # - An outlier
        # - Inconsistent OHLC relationships
        data = pd.DataFrame({
            'open': 100 + np.random.randn(len(dates)) * 5,
            'high': 105 + np.random.randn(len(dates)) * 3,
            'low': 95 + np.random.randn(len(dates)) * 3,
            'close': 100 + np.random.randn(len(dates)) * 4,
            'volume': 1000000 + np.random.randn(len(dates)) * 200000
        }, index=dates)
        
        # Add some issues
        data.iloc[5, 1] = np.nan  # Missing high price
        data.iloc[10, 0] = 1000  # Outlier in open price (too high)
        data.iloc[15, 2] = data.iloc[15, 1] + 10  # low > high (inconsistent)
        
        # Run quality check
        report = checker.check_dataframe(data)
        
        # Check report structure
        assert "missing_values" in report, "Should have missing values section"
        assert "outliers" in report, "Should have outliers section"
        assert "consistency_checks" in report, "Should have consistency checks section"
        assert "summary" in report, "Should have summary section"
        
        # Check that issues were detected
        assert report["missing_values"]["total_missing"] > 0, "Should detect missing values"
        assert len(report["outliers"]["detected"]) > 0, "Should detect outliers"
        assert len(report["consistency_checks"]["ohlc_violations"]) > 0, "Should detect OHLC violations"
        
        print(f"✓ Generated quality report with:")
        print(f"  - {report['missing_values']['total_missing']} missing values")
        print(f"  - {len(report['outliers']['detected'])} outliers")
        print(f"  - {len(report['consistency_checks']['ohlc_violations'])} OHLC violations")
        
        # Test validation for training
        is_valid = checker.validate_for_training(data)
        print(f"✓ Data validation for training: {'PASS' if is_valid else 'FAIL (expected for test data)'}")
        
        # Test report generation
        report_text = checker.generate_report(data)
        assert len(report_text) > 0, "Should generate report text"
        print(f"✓ Generated text report ({len(report_text)} characters)")
        
        return True
        
    except Exception as e:
        print(f"✗ DataQualityChecker test failed: {e}")
        import traceback
        traceback.print_exc()
        return False


def test_training_pipeline():
    """Test complete TrainingPipeline with mock components."""
    print("\n=== Testing TrainingPipeline ===")
    
    try:
        from app.data.pipeline.training_pipeline import TrainingPipeline
        from app.data.collectors.market_data import MarketDataCollector
        from app.data.processors.feature_engineer import FeatureEngineer
        from app.data.storage.parquet_store import ParquetDataStore
        from app.data.validation.data_quality import DataQualityChecker
        
        # Create temporary directory for testing
        with tempfile.TemporaryDirectory() as temp_dir:
            # Create mock client
            mock_client = MockMarketDataClient()
            
            # Create components with temp directory
            collector = MarketDataCollector(market_data_client=mock_client, cache_enabled=False)
            engineer = FeatureEngineer()
            store = ParquetDataStore(base_path=temp_dir, versioning_enabled=False)
            checker = DataQualityChecker()
            
            # Create pipeline
            pipeline = TrainingPipeline(
                data_collector=collector,
                feature_engineer=engineer,
                data_store=store,
                quality_checker=checker,
                enable_parallel_collection=False,  # Sequential for testing
                max_workers=1
            )
            
            # Test pipeline run
            async def run_pipeline_test():
                try:
                    # Run pipeline with mock data
                    results = await pipeline.run(
                        symbols=["AAPL", "MSFT"],  # Test with 2 symbols
                        start_date=datetime.now() - timedelta(days=60),
                        end_date=datetime.now(),
                        interval="1d",
                        save_raw_data=True,
                        save_features=True,
                        save_training_dataset=True,
                        run_quality_checks=True,
                        validation_split=(0.7, 0.15, 0.15)
                    )
                    
                    # Check results
                    assert results["status"] == "completed", f"Pipeline should complete, got {results['status']}"
                    assert "results" in results, "Should have results"
                    assert "metrics" in results, "Should have metrics"
                    
                    # Check metrics
                    metrics = results["metrics"]
                    assert metrics["symbol_count"] == 2, "Should process 2 symbols"
                    assert metrics["total_raw_rows"] > 0, "Should collect some data"
                    
                    # Check results structure
                    pipeline_results = results["results"]
                    if "raw_data_paths" in pipeline_results:
                        print(f"✓ Saved raw data for {len(pipeline_results['raw_data_paths'])} symbols")
                    
                    if "feature_paths" in pipeline_results:
                        print(f"✓ Saved features for {len(pipeline_results['feature_paths'])} symbols")
                    
                    if "quality_reports" in pipeline_results:
                        print(f"✓ Generated quality reports for {len(pipeline_results['quality_reports'])} symbols")
                    
                    if "dataset_paths" in pipeline_results:
                        print(f"✓ Created training dataset")
                        if "dataset_stats" in pipeline_results:
                            stats = pipeline_results["dataset_stats"]
                            print(f"  - Train: {stats.get('train_size', 0)} samples")
                            print(f"  - Validation: {stats.get('val_size', 0)} samples")
                            print(f"  - Test: {stats.get('test_size', 0)} samples")
                    
                    print(f"✓ Pipeline completed successfully with metrics:")
                    print(f"  - Symbol count: {metrics.get('symbol_count', 0)}")
                    print(f"  - Total raw rows: {metrics.get('total_raw_rows', 0)}")
                    print(f"  - Total feature rows: {metrics.get('total_feature_rows', 0)}")
                    print(f"  - Success rate: {metrics.get('success_rate', 0):.1%}")
                    
                    return results
                    
                except Exception as e:
                    print(f"✗ Pipeline run failed: {e}")
                    import traceback
                    traceback.print_exc()
                    return None
            
            # Run async test
            results = asyncio.run(run_pipeline_test())
            
            # Test pipeline status
            status = pipeline.get_status()
            assert status["status"] == "completed", f"Pipeline status should be completed, got {status['status']}"
            print(f"✓ Pipeline status: {status['status']}, progress: {status['progress']:.0%}")
            
            # Cleanup
            asyncio.run(pipeline.close())
            
            return results is not None
            
    except Exception as e:
        print(f"✗ TrainingPipeline test failed: {e}")
        import traceback
        traceback.print_exc()
        return False


def test_pipeline_integration():
    """Test integration between all pipeline components."""
    print("\n=== Testing Pipeline Integration ===")
    
    try:
        # Test that all components can work together
        print("Testing component imports and initialization...")
        
        from app.data.collectors.market_data import MarketDataCollector
        from app.data.processors.feature_engineer import FeatureEngineer
        from app.data.storage.parquet_store import ParquetDataStore
        from app.data.validation.data_quality import DataQualityChecker
        from app.data.pipeline.training_pipeline import TrainingPipeline
        
        print("✓ All components imported successfully")
        
        # Test component initialization
        collector = MarketDataCollector(cache_enabled=False)
        engineer = FeatureEngineer()
        store = ParquetDataStore()
        checker = DataQualityChecker()
        pipeline = TrainingPipeline(
            data_collector=collector,
            feature_engineer=engineer,
            data_store=store,
            quality_checker=checker
        )
        
        print("✓ All components initialized successfully")
        
        # Test method signatures
        print("Testing method signatures...")
        
        # MarketDataCollector
        assert hasattr(collector, 'collect_historical_data'), "MarketDataCollector should have collect_historical_data"
        assert hasattr(collector, 'collect_technical_indicators'), "MarketDataCollector should have collect_technical_indicators"
        assert hasattr(collector, 'close'), "MarketDataCollector should have close"
        
        # FeatureEngineer
        assert hasattr(engineer, 'process'), "FeatureEngineer should have process"
        
        # ParquetDataStore
        assert hasattr(store, 'save_raw_data'), "ParquetDataStore should have save_raw_data"
        assert hasattr(store, 'load_raw_data'), "ParquetDataStore should have load_raw_data"
        assert hasattr(store, 'save_feature_data'), "ParquetDataStore should have save_feature_data"
        assert hasattr(store, 'save_training_dataset'), "ParquetDataStore should have save_training_dataset"
        
        # DataQualityChecker
        assert hasattr(checker, 'check_dataframe'), "DataQualityChecker should have check_dataframe"
        assert hasattr(checker, 'validate_for_training'), "DataQualityChecker should have validate_for_training"
        assert hasattr(checker, 'generate_report'), "DataQualityChecker should have generate_report"
        
        # TrainingPipeline
        assert hasattr(pipeline, 'run'), "TrainingPipeline should have run"
        assert hasattr(pipeline, 'get_status'), "TrainingPipeline should have get_status"
        assert hasattr(pipeline, 'close'), "TrainingPipeline should have close"
        
        print("✓ All required methods exist")
        
        # Cleanup
        asyncio.run(collector.close())
        asyncio.run(pipeline.close())
        
        print("✓ Integration test completed successfully")
        return True
        
    except Exception as e:
        print(f"✗ Pipeline integration test failed: {e}")
        import traceback
        traceback.print_exc()
        return False


async def main():
    """Run all tests."""
    print("=" * 80)
    print("Training Data Pipeline Test Suite")
    print("=" * 80)
    
    test_results = {}
    
    # Run individual component tests
    test_results["market_data_collector"] = test_market_data_collector()
    test_results["feature_engineer"] = test_feature_engineer()
    test_results["parquet_data_store"] = test_parquet_data_store()
    test_results["data_quality_checker"] = test_data_quality_checker()
    
    # Run integration tests
    test_results["pipeline_integration"] = test_pipeline_integration()
    test_results["training_pipeline"] = test_training_pipeline()
    
    # Summary
    print("\n" + "=" * 80)
    print("Test Summary")
    print("=" * 80)
    
    passed = sum(test_results.values())
    total = len(test_results)
    
    for test_name, result in test_results.items():
        status = "✓ PASS" if result else "✗ FAIL"
        print(f"{test_name:30} {status}")
    
    print(f"\nPassed: {passed}/{total} ({passed/total*100:.1f}%)")
    
    if passed == total:
        print("\n✅ All tests passed! The data pipeline is working correctly.")
        return 0
    else:
        print(f"\n❌ {total - passed} test(s) failed.")
        return 1


if __name__ == "__main__":
    # Run async main
    exit_code = asyncio.run(main())
    sys.exit(exit_code)