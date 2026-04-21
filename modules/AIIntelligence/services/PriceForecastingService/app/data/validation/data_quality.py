"""
Data quality checking for Price Forecasting Service.

This module provides data quality validation including:
- Missing value detection
- Outlier detection
- Data consistency checks
- Statistical validation
"""

import logging
from typing import Dict, List, Optional, Any, Union, Tuple
import numpy as np
import pandas as pd
from scipy import stats
import warnings

logger = logging.getLogger(__name__)


class DataQualityChecker:
    """
    Check data quality for financial time series data.
    """
    
    def __init__(
        self,
        missing_threshold: float = 0.1,
        outlier_sigma: float = 3.0,
        price_change_limit: float = 0.5,
        volume_anomaly_factor: float = 5.0
    ):
        """
        Initialize data quality checker.
        
        Args:
            missing_threshold: Maximum allowed missing value percentage
            outlier_sigma: Sigma multiplier for outlier detection
            price_change_limit: Maximum allowed daily price change (as fraction)
            volume_anomaly_factor: Factor for volume anomaly detection
        """
        self.missing_threshold = missing_threshold
        self.outlier_sigma = outlier_sigma
        self.price_change_limit = price_change_limit
        self.volume_anomaly_factor = volume_anomaly_factor
        
        logger.info("DataQualityChecker initialized")
    
    def check_dataframe(
        self,
        df: pd.DataFrame,
        check_types: List[str] = None
    ) -> Dict[str, Any]:
        """
        Perform comprehensive data quality checks on a DataFrame.
        
        Args:
            df: DataFrame to check
            check_types: List of check types to perform
            
        Returns:
            Dictionary with check results and issues
        """
        if df.empty:
            return {"valid": False, "errors": ["DataFrame is empty"]}
        
        if check_types is None:
            check_types = ["missing", "outliers", "consistency", "statistics"]
        
        results = {
            "valid": True,
            "checks_performed": check_types,
            "issues": [],
            "warnings": [],
            "statistics": {}
        }
        
        # Check for required columns
        required_cols = ['open', 'high', 'low', 'close']
        missing_cols = [col for col in required_cols if col not in df.columns]
        if missing_cols:
            results["issues"].append(f"Missing required columns: {missing_cols}")
            results["valid"] = False
        
        # Perform requested checks
        if "missing" in check_types:
            missing_results = self._check_missing_values(df)
            results.update(missing_results)
        
        if "outliers" in check_types:
            outlier_results = self._check_outliers(df)
            results.update(outlier_results)
        
        if "consistency" in check_types:
            consistency_results = self._check_consistency(df)
            results.update(consistency_results)
        
        if "statistics" in check_types:
            stats_results = self._check_statistics(df)
            results.update(stats_results)
        
        # Update overall validity
        if results["issues"]:
            results["valid"] = False
        
        logger.info(f"Data quality check complete: {len(results['issues'])} issues, {len(results['warnings'])} warnings")
        return results
    
    def _check_missing_values(self, df: pd.DataFrame) -> Dict[str, Any]:
        """Check for missing values in the DataFrame."""
        results = {"missing_values": {}}
        
        for col in df.columns:
            missing_count = df[col].isna().sum()
            missing_pct = missing_count / len(df) * 100
            
            results["missing_values"][col] = {
                "count": int(missing_count),
                "percentage": float(missing_pct),
                "critical": missing_pct > self.missing_threshold * 100
            }
            
            if missing_pct > self.missing_threshold * 100:
                results.setdefault("issues", []).append(
                    f"High missing values in {col}: {missing_pct:.1f}%"
                )
            elif missing_pct > 0:
                results.setdefault("warnings", []).append(
                    f"Missing values in {col}: {missing_pct:.1f}%"
                )
        
        return results
    
    def _check_outliers(self, df: pd.DataFrame) -> Dict[str, Any]:
        """Check for outliers in numerical columns."""
        results = {"outliers": {}}
        
        numerical_cols = df.select_dtypes(include=[np.number]).columns
        
        for col in numerical_cols:
            if col not in df.columns or df[col].isna().all():
                continue
            
            # Remove NaN for calculation
            data = df[col].dropna()
            if len(data) < 10:  # Need enough data for outlier detection
                continue
            
            # Calculate z-scores
            z_scores = np.abs(stats.zscore(data))
            
            # Identify outliers
            outlier_mask = z_scores > self.outlier_sigma
            outlier_count = outlier_mask.sum()
            outlier_pct = outlier_count / len(data) * 100
            
            results["outliers"][col] = {
                "count": int(outlier_count),
                "percentage": float(outlier_pct),
                "indices": data[outlier_mask].index.tolist() if outlier_count > 0 else []
            }
            
            if outlier_pct > 5:  # More than 5% outliers is concerning
                results.setdefault("issues", []).append(
                    f"High outlier percentage in {col}: {outlier_pct:.1f}%"
                )
            elif outlier_count > 0:
                results.setdefault("warnings", []).append(
                    f"Outliers detected in {col}: {outlier_count} ({outlier_pct:.1f}%)"
                )
        
        return results
    
    def _check_consistency(self, df: pd.DataFrame) -> Dict[str, Any]:
        """Check data consistency (OHLC relationships, volume, etc.)."""
        results = {"consistency_issues": []}
        
        # Check OHLC relationships
        if all(col in df.columns for col in ['high', 'low', 'open', 'close']):
            # High should be >= Low
            high_low_invalid = (df['high'] < df['low']).sum()
            if high_low_invalid > 0:
                results["consistency_issues"].append(
                    f"High < Low in {high_low_invalid} rows"
                )
                results.setdefault("issues", []).append(
                    f"High < Low relationship violated in {high_low_invalid} rows"
                )
            
            # High should be >= Open and Close
            high_open_invalid = (df['high'] < df['open']).sum()
            high_close_invalid = (df['high'] < df['close']).sum()
            
            if high_open_invalid > 0 or high_close_invalid > 0:
                results["consistency_issues"].append(
                    f"High not highest price in {max(high_open_invalid, high_close_invalid)} rows"
                )
                results.setdefault("warnings", []).append(
                    f"High not highest price in some rows"
                )
            
            # Low should be <= Open and Close
            low_open_invalid = (df['low'] > df['open']).sum()
            low_close_invalid = (df['low'] > df['close']).sum()
            
            if low_open_invalid > 0 or low_close_invalid > 0:
                results["consistency_issues"].append(
                    f"Low not lowest price in {max(low_open_invalid, low_close_invalid)} rows"
                )
                results.setdefault("warnings", []).append(
                    f"Low not lowest price in some rows"
                )
        
        # Check price changes (shouldn't be too extreme)
        if 'close' in df.columns:
            price_changes = df['close'].pct_change().abs()
            extreme_changes = (price_changes > self.price_change_limit).sum()
            
            if extreme_changes > 0:
                results["consistency_issues"].append(
                    f"Extreme price changes (> {self.price_change_limit*100:.1f}%) in {extreme_changes} rows"
                )
                results.setdefault("issues", []).append(
                    f"Extreme price changes detected in {extreme_changes} rows"
                )
        
        # Check volume anomalies
        if 'volume' in df.columns:
            # Look for volume spikes compared to rolling average
            volume_ma = df['volume'].rolling(window=20, min_periods=5).mean()
            volume_ratio = df['volume'] / volume_ma
            volume_anomalies = (volume_ratio > self.volume_anomaly_factor).sum()
            
            if volume_anomalies > 0:
                results["consistency_issues"].append(
                    f"Volume anomalies (> {self.volume_anomaly_factor}x average) in {volume_anomalies} rows"
                )
                results.setdefault("warnings", []).append(
                    f"Volume anomalies detected in {volume_anomalies} rows"
                )
        
        # Check for duplicate indices
        duplicate_indices = df.index.duplicated().sum()
        if duplicate_indices > 0:
            results["consistency_issues"].append(
                f"Duplicate indices found: {duplicate_indices}"
            )
            results.setdefault("issues", []).append(
                f"Duplicate indices found: {duplicate_indices}"
            )
        
        return results
    
    def _check_statistics(self, df: pd.DataFrame) -> Dict[str, Any]:
        """Calculate and check statistical properties."""
        results = {"statistics": {}}
        
        numerical_cols = df.select_dtypes(include=[np.number]).columns
        
        for col in numerical_cols:
            if col not in df.columns or df[col].isna().all():
                continue
            
            data = df[col].dropna()
            if len(data) < 2:
                continue
            
            stats_dict = {
                "count": int(len(data)),
                "mean": float(data.mean()),
                "std": float(data.std()),
                "min": float(data.min()),
                "25%": float(data.quantile(0.25)),
                "50%": float(data.quantile(0.50)),
                "75%": float(data.quantile(0.75)),
                "max": float(data.max()),
                "skew": float(data.skew()),
                "kurtosis": float(data.kurtosis()),
                "zeros": int((data == 0).sum()),
                "zeros_pct": float((data == 0).sum() / len(data) * 100)
            }
            
            results["statistics"][col] = stats_dict
            
            # Check for suspicious statistics
            if col == 'volume' and stats_dict["zeros_pct"] > 50:
                results.setdefault("warnings", []).append(
                    f"High zero volume percentage: {stats_dict['zeros_pct']:.1f}%"
                )
            
            if stats_dict["std"] == 0 and col not in ['volume']:
                results.setdefault("warnings", []).append(
                    f"Zero standard deviation in {col}"
                )
        
        return results
    
    def generate_report(
        self,
        check_results: Dict[str, Any],
        include_details: bool = True
    ) -> str:
        """
        Generate a human-readable quality report.
        
        Args:
            check_results: Results from check_dataframe
            include_details: Whether to include detailed statistics
            
        Returns:
            Formatted report string
        """
        report = []
        report.append("=" * 60)
        report.append("DATA QUALITY REPORT")
        report.append("=" * 60)
        
        # Overall status
        status = "PASS" if check_results.get("valid", False) else "FAIL"
        report.append(f"Overall Status: {status}")
        report.append("")
        
        # Issues and warnings
        issues = check_results.get("issues", [])
        warnings = check_results.get("warnings", [])
        
        if issues:
            report.append("CRITICAL ISSUES:")
            for issue in issues:
                report.append(f"  ✗ {issue}")
            report.append("")
        
        if warnings:
            report.append("WARNINGS:")
            for warning in warnings:
                report.append(f"  ⚠ {warning}")
            report.append("")
        
        # Missing values summary
        missing_data = check_results.get("missing_values", {})
        if missing_data:
            report.append("MISSING VALUES:")
            for col, stats in missing_data.items():
                if stats["count"] > 0:
                    status = "✗" if stats["critical"] else "⚠"
                    report.append(f"  {status} {col}: {stats['count']} ({stats['percentage']:.1f}%)")
            report.append("")
        
        # Outliers summary
        outliers = check_results.get("outliers", {})
        if outliers:
            report.append("OUTLIERS:")
            for col, stats in outliers.items():
                if stats["count"] > 0:
                    report.append(f"  ⚠ {col}: {stats['count']} ({stats['percentage']:.1f}%)")
            report.append("")
        
        # Detailed statistics (if requested)
        if include_details and "statistics" in check_results:
            stats_data = check_results["statistics"]
            if stats_data:
                report.append("STATISTICAL SUMMARY:")
                for col, stats in stats_data.items():
                    report.append(f"  {col}:")
                    report.append(f"    Mean: {stats['mean']:.4f}, Std: {stats['std']:.4f}")
                    report.append(f"    Range: [{stats['min']:.4f}, {stats['max']:.4f}]")
                    report.append(f"    Skew: {stats['skew']:.4f}, Kurtosis: {stats['kurtosis']:.4f}")
                report.append("")
        
        # Recommendations
        if issues or warnings:
            report.append("RECOMMENDATIONS:")
            if issues:
                report.append("  1. Address critical issues before using data for training")
            if warnings:
                report.append("  2. Review warnings and consider data cleaning")
            if missing_data:
                report.append("  3. Consider imputation for missing values")
            report.append("")
        
        report.append("=" * 60)
        
        return "\n".join(report)
    
    def validate_for_training(
        self,
        df: pd.DataFrame,
        min_samples: int = 100,
        required_features: List[str] = None
    ) -> bool:
        """
        Validate data for model training suitability.
        
        Args:
            df: DataFrame to validate
            min_samples: Minimum number of samples required
            required_features: List of required feature columns
            
        Returns:
            True if data is suitable for training
        """
        if df.empty:
            logger.warning("DataFrame is empty")
            return False
        
        # Check sample count
        if len(df) < min_samples:
            logger.warning(f"Insufficient samples: {len(df)} < {min_samples}")
            return False
        
        # Check required features
        if required_features:
            missing_features = [f for f in required_features if f not in df.columns]
            if missing_features:
                logger.warning(f"Missing required features: {missing_features}")
                return False
        
        # Perform quality checks
        check_results = self.check_dataframe(
            df,
            check_types=["missing", "consistency"]
        )
        
        # Check for critical issues
        if check_results.get("issues"):
            logger.warning(f"Critical issues found: {len(check_results['issues'])}")
            return False
        
        # Check missing values
        missing_data = check_results.get("missing_values", {})
        for col, stats in missing_data.items():
            if stats["critical"]:
                logger.warning(f"Critical missing values in {col}: {stats['percentage']:.1f}%")
                return False
        
        logger.info(f"Data validation passed: {len(df)} samples, {len(df.columns)} features")
        return True