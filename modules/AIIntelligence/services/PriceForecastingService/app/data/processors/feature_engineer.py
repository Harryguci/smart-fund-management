"""
Feature engineering processor for Price Forecasting Service.

This module provides comprehensive feature engineering capabilities for
financial time series data, including technical indicators, statistical
features, time-based features, and lag features.
"""

import logging
from typing import Dict, List, Optional, Tuple, Any, Union
import numpy as np
import pandas as pd
from datetime import datetime, timedelta
import warnings

logger = logging.getLogger(__name__)


class FeatureEngineer:
    """
    Comprehensive feature engineering for financial time series.
    
    This class provides methods to create features from raw market data
    including technical indicators, statistical features, time features,
    and lag features for machine learning models.
    """
    
    def __init__(
        self,
        include_technical_indicators: bool = True,
        include_statistical_features: bool = True,
        include_time_features: bool = True,
        include_lag_features: bool = True,
        max_lag: int = 10,
        window_sizes: List[int] = None
    ):
        """
        Initialize feature engineer.
        
        Args:
            include_technical_indicators: Whether to calculate technical indicators
            include_statistical_features: Whether to calculate statistical features
            include_time_features: Whether to add time-based features
            include_lag_features: Whether to create lag features
            max_lag: Maximum lag for lag features
            window_sizes: List of window sizes for rolling features
        """
        self.include_technical_indicators = include_technical_indicators
        self.include_statistical_features = include_statistical_features
        self.include_time_features = include_time_features
        self.include_lag_features = include_lag_features
        self.max_lag = max_lag
        
        if window_sizes is None:
            self.window_sizes = [5, 10, 20, 50, 100]
        else:
            self.window_sizes = window_sizes
        
        logger.info(f"FeatureEngineer initialized with max_lag={max_lag}, window_sizes={self.window_sizes}")
    
    def process(
        self,
        price_df: pd.DataFrame,
        target_col: str = "close",
        return_percentages: bool = False
    ) -> pd.DataFrame:
        """
        Process raw price data into features.
        
        Args:
            price_df: DataFrame with OHLCV data (index must be datetime)
            target_col: Column to use as target for feature engineering
            return_percentages: Whether to return percentage returns
            
        Returns:
            DataFrame with engineered features
        """
        if price_df.empty:
            return pd.DataFrame()
        
        # Make a copy to avoid modifying the original
        df = price_df.copy()
        
        # Ensure we have required columns
        required_cols = ['open', 'high', 'low', 'close', 'volume']
        for col in required_cols:
            if col not in df.columns:
                raise ValueError(f"Missing required column: {col}")
        
        # Store the original index
        original_index = df.index
        
        # 1. Calculate returns and log returns
        df = self._calculate_returns(df, target_col, return_percentages)
        
        # 2. Technical indicators
        if self.include_technical_indicators:
            df = self._add_technical_indicators(df)
        
        # 3. Statistical features
        if self.include_statistical_features:
            df = self._add_statistical_features(df, target_col)
        
        # 4. Time features
        if self.include_time_features:
            df = self._add_time_features(df)
        
        # 5. Lag features
        if self.include_lag_features:
            df = self._add_lag_features(df, target_col)
        
        # Ensure index is preserved
        df.index = original_index
        
        # Fill NaN values (created by rolling windows and lags)
        df = self._handle_missing_values(df)
        
        logger.info(f"Feature engineering complete: {df.shape[1]} features created")
        return df
    
    def _calculate_returns(
        self,
        df: pd.DataFrame,
        target_col: str,
        return_percentages: bool = False
    ) -> pd.DataFrame:
        """Calculate various return metrics."""
        
        # Price returns
        df['returns'] = df[target_col].pct_change()
        df['log_returns'] = np.log(df[target_col] / df[target_col].shift(1))
        
        # Volatility (standard deviation of returns)
        for window in self.window_sizes:
            if len(df) >= window:
                df[f'volatility_{window}d'] = df['returns'].rolling(window=window).std()
                df[f'log_volatility_{window}d'] = df['log_returns'].rolling(window=window).std()
        
        # Cumulative returns
        df['cumulative_returns'] = (1 + df['returns']).cumprod() - 1
        df['cumulative_log_returns'] = df['log_returns'].cumsum()
        
        # Maximum drawdown
        df['cummax'] = df[target_col].cummax()
        df['drawdown'] = (df[target_col] - df['cummax']) / df['cummax']
        
        # Rolling drawdown
        for window in self.window_sizes:
            if len(df) >= window:
                rolling_max = df[target_col].rolling(window=window, min_periods=1).max()
                df[f'drawdown_{window}d'] = (df[target_col] - rolling_max) / rolling_max
        
        # Remove intermediate columns
        if 'cummax' in df.columns:
            df = df.drop('cummax', axis=1)
        
        return df
    
    def _add_technical_indicators(self, df: pd.DataFrame) -> pd.DataFrame:
        """Add technical indicators to the DataFrame."""
        
        try:
            import pandas_ta as ta
        except ImportError:
            logger.warning("pandas_ta not installed, skipping technical indicators")
            return df
        
        # Moving averages
        for window in self.window_sizes:
            if len(df) >= window:
                df[f'sma_{window}'] = ta.sma(df['close'], length=window)
                df[f'ema_{window}'] = ta.ema(df['close'], length=window)
        
        # Exponential moving averages (common periods)
        ema_periods = [12, 26]
        for period in ema_periods:
            if len(df) >= period:
                df[f'ema_{period}'] = ta.ema(df['close'], length=period)
        
        # RSI (Relative Strength Index)
        rsi_periods = [14, 7, 21]
        for period in rsi_periods:
            if len(df) >= period:
                df[f'rsi_{period}'] = ta.rsi(df['close'], length=period)
        
        # MACD
        if len(df) >= 26:
            macd = ta.macd(df['close'])
            if macd is not None:
                df['macd'] = macd['MACD_12_26_9']
                df['macd_signal'] = macd['MACDs_12_26_9']
                df['macd_hist'] = macd['MACDh_12_26_9']
        
        # Bollinger Bands
        if len(df) >= 20:
            bb = ta.bbands(df['close'], length=20)
            if bb is not None:
                df['bb_upper'] = bb['BBU_20_2.0']
                df['bb_middle'] = bb['BBM_20_2.0']
                df['bb_lower'] = bb['BBL_20_2.0']
                df['bb_width'] = (df['bb_upper'] - df['bb_lower']) / df['bb_middle']
                df['bb_position'] = (df['close'] - df['bb_lower']) / (df['bb_upper'] - df['bb_lower'])
        
        # Average True Range (ATR)
        if len(df) >= 14:
            df['atr_14'] = ta.atr(df['high'], df['low'], df['close'], length=14)
        
        # Stochastic Oscillator
        if len(df) >= 14:
            stoch = ta.stoch(df['high'], df['low'], df['close'])
            if stoch is not None:
                df['stoch_k'] = stoch['STOCHk_14_3_3']
                df['stoch_d'] = stoch['STOCHd_14_3_3']
        
        # On-Balance Volume (OBV)
        df['obv'] = ta.obv(df['close'], df['volume'])
        
        # Money Flow Index (MFI)
        if len(df) >= 14:
            df['mfi_14'] = ta.mfi(df['high'], df['low'], df['close'], df['volume'], length=14)
        
        # Commodity Channel Index (CCI)
        if len(df) >= 20:
            df['cci_20'] = ta.cci(df['high'], df['low'], df['close'], length=20)
        
        # Average Directional Index (ADX)
        if len(df) >= 14:
            df['adx_14'] = ta.adx(df['high'], df['low'], df['close'], length=14)
        
        # Volume indicators
        df['volume_sma_20'] = ta.sma(df['volume'], length=20)
        df['volume_ratio'] = df['volume'] / df['volume_sma_20']
        
        return df
    
    def _add_statistical_features(
        self,
        df: pd.DataFrame,
        target_col: str
    ) -> pd.DataFrame:
        """Add statistical features to the DataFrame."""
        
        # Rolling statistics for price
        for window in self.window_sizes:
            if len(df) >= window:
                # Price statistics
                df[f'rolling_mean_{window}'] = df[target_col].rolling(window=window).mean()
                df[f'rolling_std_{window}'] = df[target_col].rolling(window=window).std()
                df[f'rolling_min_{window}'] = df[target_col].rolling(window=window).min()
                df[f'rolling_max_{window}'] = df[target_col].rolling(window=window).max()
                df[f'rolling_median_{window}'] = df[target_col].rolling(window=window).median()
                df[f'rolling_skew_{window}'] = df[target_col].rolling(window=window).skew()
                df[f'rolling_kurtosis_{window}'] = df[target_col].rolling(window=window).kurt()
                
                # Volume statistics
                if 'volume' in df.columns:
                    df[f'volume_mean_{window}'] = df['volume'].rolling(window=window).mean()
                    df[f'volume_std_{window}'] = df['volume'].rolling(window=window).std()
        
        # Z-score (price relative to rolling mean and std)
        for window in self.window_sizes:
            if len(df) >= window:
                rolling_mean = df[target_col].rolling(window=window).mean()
                rolling_std = df[target_col].rolling(window=window).std()
                df[f'zscore_{window}'] = (df[target_col] - rolling_mean) / rolling_std
        
        # Price position in recent range
        for window in self.window_sizes:
            if len(df) >= window:
                rolling_min = df[target_col].rolling(window=window).min()
                rolling_max = df[target_col].rolling(window=window).max()
                df[f'price_position_{window}'] = (df[target_col] - rolling_min) / (rolling_max - rolling_min + 1e-10)
        
        # Rate of change
        for window in self.window_sizes:
            if len(df) >= window:
                df[f'roc_{window}'] = df[target_col].pct_change(periods=window)
        
        # Historical volatility (annualized)
        for window in self.window_sizes:
            if len(df) >= window:
                daily_vol = df['returns'].rolling(window=window).std()
                df[f'ann_volatility_{window}'] = daily_vol * np.sqrt(252)  # Annualized
        
        # Correlation with volume
        if 'volume' in df.columns and 'returns' in df.columns:
            for window in self.window_sizes:
                if len(df) >= window:
                    df[f'corr_volume_returns_{window}'] = df['returns'].rolling(window=window).corr(df['volume'])
        
        return df
    
    def _add_time_features(self, df: pd.DataFrame) -> pd.DataFrame:
        """Add time-based features to the DataFrame."""
        
        if df.index is None or not isinstance(df.index, pd.DatetimeIndex):
            logger.warning("DataFrame index is not DatetimeIndex, skipping time features")
            return df
        
        # Extract time components
        df['day_of_week'] = df.index.dayofweek  # Monday=0, Sunday=6
        df['day_of_month'] = df.index.day
        df['week_of_year'] = df.index.isocalendar().week
        df['month'] = df.index.month
        df['quarter'] = df.index.quarter
        df['year'] = df.index.year
        
        # Cyclical encoding for day of week and month
        df['day_of_week_sin'] = np.sin(2 * np.pi * df['day_of_week'] / 7)
        df['day_of_week_cos'] = np.cos(2 * np.pi * df['day_of_week'] / 7)
        df['month_sin'] = np.sin(2 * np.pi * df['month'] / 12)
        df['month_cos'] = np.cos(2 * np.pi * df['month'] / 12)
        
        # Business day indicator
        df['is_business_day'] = df.index.dayofweek < 5
        
        # Month end/start
        df['is_month_end'] = df.index.is_month_end
        df['is_month_start'] = df.index.is_month_start
        df['is_quarter_end'] = df.index.is_quarter_end
        df['is_quarter_start'] = df.index.is_quarter_start
        df['is_year_end'] = df.index.is_year_end
        df['is_year_start'] = df.index.is_year_start
        
        # Days to next earnings (placeholder - would need earnings calendar)
        # df['days_to_earnings'] = ... 
        
        # Holiday effects (simplified - could be enhanced with actual holiday calendar)
        df['is_holiday_season'] = df['month'].isin([11, 12])  # Nov-Dec
        
        # Market hours (simplified - assumes daily data)
        df['is_market_open'] = True  # For daily data
        
        return df
    
    def _add_lag_features(
        self,
        df: pd.DataFrame,
        target_col: str
    ) -> pd.DataFrame:
        """Add lag features to the DataFrame."""
        
        # Lag features for price
        for lag in range(1, self.max_lag + 1):
            df[f'{target_col}_lag_{lag}'] = df[target_col].shift(lag)
        
        # Lag features for returns
        if 'returns' in df.columns:
            for lag in range(1, min(self.max_lag, 5) + 1):
                df[f'returns_lag_{lag}'] = df['returns'].shift(lag)
        
        # Lag features for volume
        if 'volume' in df.columns:
            for lag in range(1, min(self.max_lag, 5) + 1):
                df[f'volume_lag_{lag}'] = df['volume'].shift(lag)
        
        # Difference features (price differences)
        for lag in [1, 2, 3, 5, 10]:
            if f'{target_col}_lag_{lag}' in df.columns:
                df[f'{target_col}_diff_{lag}'] = df[target_col] - df[f'{target_col}_lag_{lag}']
        
        # Moving averages of lagged features
        for window in [5, 10, 20]:
            lag_cols = [f'{target_col}_lag_{lag}' for lag in range(1, window + 1)]
            available_cols = [col for col in lag_cols if col in df.columns]
            if available_cols:
                df[f'{target_col}_lag_ma_{window}'] = df[available_cols].mean(axis=1)
        
        return df
    
    def _handle_missing_values(self, df: pd.DataFrame) -> pd.DataFrame:
        """Handle missing values in the DataFrame."""
        
        # Fill forward first (for time-series data)
        df = df.fillna(method='ffill')
        
        # Fill backward for any remaining NAs
        df = df.fillna(method='bfill')
        
        # Fill any remaining NAs with column mean
        for col in df.columns:
            if df[col].isna().any():
                df[col] = df[col].fillna(df[col].mean())
        
        return df
    
    def get_feature_categories(self) -> Dict[str, List[str]]:
        """Get dictionary of feature categories and their columns."""
        
        # This would be populated based on actual features created
        # For now, return a template
        return {
            'price_features': ['open', 'high', 'low', 'close', 'volume'],
            'return_features': ['returns', 'log_returns', 'cumulative_returns'],
            'technical_indicators': ['rsi_14', 'macd', 'bb_upper', 'bb_lower'],
            'statistical_features': ['rolling_mean_20', 'rolling_std_20', 'zscore_20'],
            'time_features': ['day_of_week', 'month', 'is_business_day'],
            'lag_features': ['close_lag_1', 'close_lag_2', 'returns_lag_1']
        }
    
    def describe_features(self, df: pd.DataFrame) -> pd.DataFrame:
        """Generate descriptive statistics for features."""
        
        if df.empty:
            return pd.DataFrame()
        
        stats = pd.DataFrame({
            'feature': df.columns,
            'dtype': df.dtypes.astype(str).values,
            'non_null': df.notna().sum().values,
            'null': df.isna().sum().values,
            'null_pct': (df.isna().sum() / len(df) * 100).values,
            'mean': df.mean().values,
            'std': df.std().values,
            'min': df.min().values,
            '25%': df.quantile(0.25).values,
            '50%': df.quantile(0.50).values,
            '75%': df.quantile(0.75).values,
            'max': df.max().values,
        })
        
        return stats
    
    def select_features(
        self,
        df: pd.DataFrame,
        feature_list: List[str] = None,
        exclude_patterns: List[str] = None
    ) -> pd.DataFrame:
        """
        Select specific features from the engineered DataFrame.
        
        Args:
            df: DataFrame with engineered features
            feature_list: List of specific features to include
            exclude_patterns: List of regex patterns to exclude
            
        Returns:
            DataFrame with selected features
        """
        if df.empty:
            return df
        
        if feature_list is not None:
            # Select only specified features
            available_features = [f for f in feature_list if f in df.columns]
            missing_features = [f for f in feature_list if f not in df.columns]
            
            if missing_features:
                logger.warning(f"Missing features: {missing_features}")
            
            return df[available_features]
        
        if exclude_patterns is not None:
            import re
            columns_to_keep = []
            for col in df.columns:
                exclude = False
                for pattern in exclude_patterns:
                    if re.search(pattern, col):
                        exclude = True
                        break
                if not exclude:
                    columns_to_keep.append(col)
            
            return df[columns_to_keep]
        
        # Return all features
        return df