"""Feature pipeline for deep learning forecast models.

Transforms raw EOD bars + feature store data into PyTorch Forecasting
compatible TimeSeriesDataSet sequences.
"""

import logging
from datetime import date, datetime, timedelta
from typing import List, Optional, Dict, Any, Tuple

import numpy as np
import pandas as pd
import pytorch_lightning as pl
from pytorch_forecasting import TimeSeriesDataSet
from pytorch_forecasting.data import GroupNormalizer
from sklearn.preprocessing import StandardScaler

from app.core.forecast_config import TFT as tft_cfg
from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.models import TickerFeature
from app.integrations.redis_client import redis_client
from app.services.market_data_client import fetch_eod_bars

logger = logging.getLogger(__name__)


def compute_log_returns(closes: np.ndarray) -> np.ndarray:
    """Compute log returns from close prices, avoiding log(0)."""
    closes = np.asarray(closes, dtype=np.float64)
    # Avoid division issues: shift values slightly if any are 0
    if (closes <= 0).any():
        closes = np.maximum(closes, 1e-8)
    log_rets = np.diff(np.log(closes))
    # Replace inf/nan with 0
    log_rets = np.nan_to_num(log_rets, nan=0.0, posinf=0.0, neginf=0.0)
    return log_rets


def compute_rsi(close_prices: np.ndarray, period: int = 14) -> np.ndarray:
    """Compute RSI with Wilder's smoothing. Returns array of same length as close_prices."""
    if len(close_prices) < period + 1:
        return np.full_like(close_prices, 50.0)
    
    deltas = np.diff(close_prices)
    gains = np.maximum(deltas, 0)
    losses = np.maximum(-deltas, 0)
    
    avg_gain = np.full(len(close_prices), np.nan)
    avg_loss = np.full(len(close_prices), np.nan)
    
    avg_gain[period] = np.mean(gains[:period])
    avg_loss[period] = np.mean(losses[:period])
    
    for i in range(period + 1, len(close_prices)):
        avg_gain[i] = (avg_gain[i - 1] * (period - 1) + gains[i - 1]) / period
        avg_loss[i] = (avg_loss[i - 1] * (period - 1) + losses[i - 1]) / period
    
    rs = avg_gain / np.maximum(avg_loss, 1e-10)
    rsi = 100.0 - (100.0 / (1.0 + rs))
    rsi = np.nan_to_num(rsi, nan=50.0)
    return rsi


def compute_macd(close_prices: np.ndarray) -> np.ndarray:
    """Compute MACD line (12-day EMA - 26-day EMA)."""
    if len(close_prices) < 26:
        return np.full_like(close_prices, 0.0)
    
    def ema(data: np.ndarray, span: int) -> np.ndarray:
        result = np.full_like(data, np.nan)
        result[0] = data[0]
        alpha = 2.0 / (span + 1)
        for i in range(1, len(data)):
            result[i] = alpha * data[i] + (1 - alpha) * result[i - 1]
        return result
    
    ema12 = ema(close_prices, 12)
    ema26 = ema(close_prices, 26)
    macd = ema12 - ema26
    return np.nan_to_num(macd, nan=0.0)


def compute_volatility_20d(close_prices: np.ndarray) -> np.ndarray:
    """20-day rolling volatility (std of log returns)."""
    if len(close_prices) < 21:
        return np.full_like(close_prices, 0.02)  # default ~2% vol
    
    log_rets = compute_log_returns(close_prices)
    vol = np.full(len(close_prices), np.nan)
    # Pad front with first valid value
    for i in range(20, len(close_prices)):
        vol[i] = np.std(log_rets[i - 20:i], ddof=1)
    
    # Fill NaN with median
    median_vol = np.nanmedian(vol) if not np.isnan(vol).all() else 0.02
    vol = np.nan_to_num(vol, nan=median_vol)
    return vol


def build_symbol_dataframe(
    symbol: str,
    eod_bars: List[Dict[str, Any]],
    features: List[TickerFeature],
) -> Optional[pd.DataFrame]:
    """
    Build a single-symbol DataFrame sorted by date with all features needed
    for TFT training/inference.

    Args:
        symbol: Ticker symbol.
        eod_bars: List of EOD bar dicts with at least 'date' and 'close'.
        features: List of TickerFeature rows from feature store.

    Returns:
        DataFrame with columns: date, close, log_return, volume, rsi_14,
        macd, sentiment_score, volatility_20d, day_of_week, month, time_idx
        or None if insufficient data.
    """
    if not eod_bars or len(eod_bars) < 10:
        logger.warning("Insufficient EOD bars for %s: %d", symbol, len(eod_bars or []))
        return None

    # Build base DataFrame from EOD bars
    rows = []
    for bar in eod_bars:
        try:
            d = bar.get("date") or bar.get("Date")
            if isinstance(d, str):
                d = pd.to_datetime(d).date()
            elif isinstance(d, datetime):
                d = d.date()
            close_val = float(bar.get("close", 0) or bar.get("Close", 0))
            volume_val = float(bar.get("volume", 0) or bar.get("Volume", 0) or 0)
            rows.append({"date": d, "close": close_val, "volume": volume_val})
        except (ValueError, TypeError):
            continue

    if len(rows) < 10:
        return None

    df = pd.DataFrame(rows).drop_duplicates(subset=["date"]).sort_values("date").reset_index(drop=True)
    df = df[df["close"] > 0].reset_index(drop=True)
    if len(df) < 10:
        return None

    # Compute derived features
    close_arr = df["close"].values.astype(np.float64)

    # Log returns
    log_rets = compute_log_returns(close_arr)
    df["log_return"] = np.concatenate([[0.0], log_rets])

    # RSI
    df["rsi_14"] = compute_rsi(close_arr, period=14)

    # MACD
    df["macd"] = compute_macd(close_arr)

    # 20-day volatility
    df["volatility_20d"] = compute_volatility_20d(close_arr)

    # Calendar features
    df["day_of_week"] = pd.to_datetime(df["date"]).dt.dayofweek.values
    df["month"] = pd.to_datetime(df["date"]).dt.month.values

    # Time index (required by TFT) — days since earliest date
    df["time_idx"] = (pd.to_datetime(df["date"]) - pd.to_datetime(df["date"].iloc[0])).dt.days.values

    # Group (single symbol) — required by TFT's GroupNormalizer
    df["group"] = symbol

    # Merge feature store data (RSI, sentiment) on date
    if features:
        feat_dict = {}
        for f in features:
            feat_dict[f.date.isoformat()] = {
                "rsi_14_fs": f.rsi_14,
                "sentiment_score": f.sentiment_score,
            }
        df["rsi_14_fs"] = pd.to_datetime(df["date"]).apply(
            lambda d: feat_dict.get(d.isoformat(), {}).get("rsi_14_fs")
        )
        df["sentiment_score"] = pd.to_datetime(df["date"]).apply(
            lambda d: feat_dict.get(d.isoformat(), {}).get("sentiment_score")
        )
        # Fill missing sentiment with 0
        df["sentiment_score"] = df["sentiment_score"].fillna(0.0).astype(np.float64)
        # Override RSI with feature store RSI if available
        if df["rsi_14_fs"].notna().any():
            df["rsi_14"] = df["rsi_14_fs"].fillna(df["rsi_14"])
        df = df.drop(columns=["rsi_14_fs"], errors="ignore")
    else:
        df["sentiment_score"] = 0.0

    # Ensure all numeric columns are float64
    numeric_cols = ["close", "log_return", "volume", "rsi_14", "macd",
                    "sentiment_score", "volatility_20d", "time_idx"]
    for col in numeric_cols:
        if col in df.columns:
            df[col] = pd.to_numeric(df[col], errors="coerce").fillna(0.0)

    logger.info(
        "Built DataFrame for %s: %d rows, date range %s to %s",
        symbol, len(df), df["date"].iloc[0], df["date"].iloc[-1]
    )
    return df


async def build_multi_symbol_dataset(
    symbols: List[str],
    repo: FeatureStoreRepository,
    min_bars: int = tft_cfg.min_train_samples,
) -> pd.DataFrame:
    """
    Build a combined DataFrame for multiple symbols suitable for TFT training.

    Args:
        symbols: List of ticker symbols.
        repo: Feature store repository for fetching features.
        min_bars: Minimum number of EOD bars per symbol to include.

    Returns:
        Combined DataFrame with all symbols, or empty DataFrame if none qualify.
    """
    all_dfs = []
    for symbol in symbols:
        try:
            # Fetch EOD bars (2 years of history)
            eod_bars = await fetch_eod_bars(
                symbol,
                bearer_token="",
                from_date=(date.today() - timedelta(days=730)),
                limit=600
            )
            features = await repo.get_latest_features(symbol, limit=500)

            df = build_symbol_dataframe(symbol, eod_bars, features)
            if df is not None and len(df) >= min_bars:
                # Assign unique group ID for multi-symbol training
                all_dfs.append(df)
                logger.info("  ✓ %s: %d rows", symbol, len(df))
            else:
                logger.info("  ✗ %s: insufficient data (%s rows)", symbol, len(df) if df is not None else 0)
        except Exception as e:
            logger.warning("Failed to build data for %s: %s", symbol, e, exc_info=True)
            continue

    if not all_dfs:
        logger.warning("No symbols have sufficient data for TFT training")
        return pd.DataFrame()

    combined = pd.concat(all_dfs, ignore_index=True)
    logger.info("Combined dataset: %d rows across %d symbols", len(combined), len(all_dfs))
    return combined


def create_tft_dataset(
    df: pd.DataFrame,
    training: bool = True,
    scaler: Optional[GroupNormalizer] = None,
) -> Tuple[TimeSeriesDataSet, GroupNormalizer]:
    """
    Create a PyTorch Forecasting TimeSeriesDataSet for TFT.

    Args:
        df: DataFrame with required columns.
        training: True for training dataset, False for validation/test.
        scaler: Existing normalizer to reuse (for validation/test).

    Returns:
        (TimeSeriesDataSet, GroupNormalizer) tuple.
    """
    if df.empty:
        raise ValueError("Empty DataFrame cannot be used to create TFT dataset")

    required_cols = set(tft_cfg.time_varying_unknown_reals + tft_cfg.time_varying_known_reals
                        + tft_cfg.time_varying_known_categoricals + ["group"])
    missing = required_cols - set(df.columns)
    if missing:
        raise ValueError(f"DataFrame missing required columns: {missing}")

    # Ensure categorical columns are string type
    for cat_col in tft_cfg.time_varying_known_categoricals:
        if cat_col in df.columns:
            df[cat_col] = df[cat_col].astype(str)

    if scaler is None and training:
        # Multi-group normalizer: targets scaled per group
        target_normalizer = GroupNormalizer(
            groups=["group"],
            transformation=None,  # raw values, TFT will handle log if needed
            center=True,
            scale_by_group=True,
        )
    else:
        target_normalizer = scaler  # reuse for val/test

    dataset = TimeSeriesDataSet(
        df,
        time_idx="time_idx",
        target=tft_cfg.target,
        group_ids=["group"],
        max_encoder_length=tft_cfg.max_encoder_length,
        max_prediction_length=tft_cfg.max_prediction_length,
        min_encoder_length=tft_cfg.max_encoder_length // 2,
        min_prediction_length=1,
        static_categoricals=tft_cfg.static_categoricals,
        static_reals=tft_cfg.static_reals,
        time_varying_known_categoricals=tft_cfg.time_varying_known_categoricals,
        time_varying_known_reals=tft_cfg.time_varying_known_reals,
        time_varying_unknown_reals=tft_cfg.time_varying_unknown_reals,
        add_relative_time_idx=True,
        add_target_scales=True,
        add_encoder_length=True,
        target_normalizer=target_normalizer,
        allow_missing_timesteps=True,
    )

    return dataset, target_normalizer


def split_dataset(
    dataset: TimeSeriesDataSet,
    val_ratio: float = tft_cfg.val_ratio,
    test_ratio: float = tft_cfg.test_ratio,
) -> Tuple[TimeSeriesDataSet, TimeSeriesDataSet, TimeSeriesDataSet]:
    """
    Split dataset into training, validation, and test sets.
    Uses temporal split (latest data for test).
    """
    # Get the maximum time_idx per group
    df = dataset.data
    max_times = df.groupby("group")["time_idx"].max()

    val_cutoff = max_times.quantile(1.0 - test_ratio - val_ratio)
    test_cutoff = max_times.quantile(1.0 - test_ratio)

    train_df = df[df["time_idx"] <= val_cutoff].copy()
    val_df = df[(df["time_idx"] > val_cutoff) & (df["time_idx"] <= test_cutoff)].copy()
    test_df = df[df["time_idx"] > test_cutoff].copy()

    # Re-create datasets with the same normalizer
    train_dataset, normalizer = create_tft_dataset(train_df, training=True)
    val_dataset, _ = create_tft_dataset(val_df, training=False, scaler=normalizer)
    test_dataset, _ = create_tft_dataset(test_df, training=False, scaler=normalizer)

    logger.info(
        "Dataset split: train=%d, val=%d, test=%d (time cutoff: val<%.0f, test<%.0f)",
        len(train_dataset), len(val_dataset), len(test_dataset),
        val_cutoff, test_cutoff
    )
    return train_dataset, val_dataset, test_dataset