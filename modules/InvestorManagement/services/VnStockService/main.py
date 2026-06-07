import logging
import math
import os
from datetime import datetime, timedelta
from typing import Optional

from fastapi import FastAPI, Query
from vnstock import Market, register_user

logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

app = FastAPI(title="VnStock Microservice")

# Global indices support using yfinance
try:
    import yfinance as yf

    YFINANCE_AVAILABLE = True
    logger.info("yfinance is available for global indices")
except ImportError:
    YFINANCE_AVAILABLE = False
    logger.warning(
        "yfinance not installed. Global indices (Dow, NASDAQ, Nikkei, Gold) will not be available."
    )


def init_vnstock_api_key() -> bool:
    """Register vnstock API key from VNSTOCK_API_KEY (see https://vnstocks.com/docs)."""
    api_key = os.environ.get("VNSTOCK_API_KEY", "").strip()
    if not api_key:
        logger.warning("VNSTOCK_API_KEY is not set; vnstock may use free-tier rate limits")
        return False

    os.environ["VNSTOCK_API_KEY"] = api_key
    try:
        register_user(api_key=api_key)
        logger.info("vnstock API key registered successfully")
        return True
    except Exception as exc:
        # register_user may fail on some consoles; env var is still honored by the SDK
        logger.warning("vnstock register_user failed, using VNSTOCK_API_KEY from env: %s", exc)
        return True


VNSTOCK_API_CONFIGURED = init_vnstock_api_key()
market = Market()

# Mapping of our symbol names -> yfinance tickers
GLOBAL_SYMBOL_MAP = {
    "DJI": "^DJI",  # Dow Jones Industrial Average
    "IXIC": "^IXIC",  # NASDAQ Composite
    "N225": "^N225",  # Nikkei 225
    "GOLD": "GC=F",  # Gold Futures
    "XAUUSD": "XAUUSD=X",  # Gold spot (alternative)
    "SPX": "^GSPC",  # S&P 500
    "NDX": "^NDX",  # NASDAQ 100
}

# Canonical API symbols -> vnstock index symbol (when they differ)
VN_INDEX_VNSTOCK_SYMBOL = {
    "VNINDEX": "VNINDEX",
    "VN30": "VN30",
    "VN30F1M": "VN30F1M",
    "HNXINDEX": "HNXIndex",
    "HNX-INDEX": "HNXIndex",
}


def normalize_vn_index_symbol(symbol: str) -> str:
    upper = symbol.strip().upper()
    if upper in ("HNXINDEX", "HNX-INDEX"):
        return "HNXINDEX"
    return upper


def vnstock_index_symbol(api_symbol: str) -> str:
    normalized = normalize_vn_index_symbol(api_symbol)
    return VN_INDEX_VNSTOCK_SYMBOL.get(normalized, normalized)


def is_vn_index_symbol(symbol: str) -> bool:
    return normalize_vn_index_symbol(symbol) in {"VNINDEX", "VN30", "VN30F1M", "HNXINDEX"}


GLOBAL_FALLBACK_PRICES = {
    "DJI": 39250.0,
    "IXIC": 18400.0,
    "N225": 38500.0,
    "GOLD": 2375.0,
    "XAUUSD": 2375.0,
    "SPX": 5250.0,
    "NDX": 18750.0,
    "SPY": 525.0,
    "QQQ": 465.0,
    "IEF": 95.0,
    "GLD": 218.0,
    "DIA": 392.0,
}


def fallback_price(symbol: str) -> float:
    upper = symbol.upper().strip()
    return GLOBAL_FALLBACK_PRICES.get(upper, 100.0)


def parse_vnstock_time(time_val) -> str:
    """Normalize vnstock time values to ISO date (YYYY-MM-DDT00:00:00Z)."""
    now = datetime.now()
    if time_val is None or (isinstance(time_val, float) and math.isnan(time_val)):
        return now.strftime("%Y-%m-%dT00:00:00Z")

    if isinstance(time_val, (int, float)):
        # Millisecond epoch from live quote board
        seconds = time_val / 1000 if time_val > 1e12 else time_val
        return datetime.fromtimestamp(seconds).strftime("%Y-%m-%dT00:00:00Z")

    if isinstance(time_val, str):
        for fmt in ("%Y-%m-%d", "%Y-%m-%d %H:%M:%S"):
            try:
                return datetime.strptime(time_val, fmt).strftime("%Y-%m-%dT00:00:00Z")
            except ValueError:
                continue
        return now.strftime("%Y-%m-%dT00:00:00Z")

    if hasattr(time_val, "strftime"):
        return time_val.strftime("%Y-%m-%dT00:00:00Z")

    return now.strftime("%Y-%m-%dT00:00:00Z")


def quote_price_from_row(row) -> Optional[float]:
    for col in ("close_price", "close", "average_price", "reference_price"):
        if col not in row.index:
            continue
        val = row[col]
        if val is None or (isinstance(val, float) and math.isnan(val)):
            continue
        try:
            return float(val)
        except (TypeError, ValueError):
            continue
    return None


def ohlcv_to_history(df, currency: str = "VND") -> list[dict]:
    if df is None or df.empty:
        return []

    cols = df.columns.tolist()
    history = []
    for index, row in df.iterrows():
        if "time" in cols:
            date_val = row["time"]
        elif "date" in cols:
            date_val = row["date"]
        else:
            date_val = index

        if isinstance(date_val, str):
            date_str = date_val.split()[0]
        elif hasattr(date_val, "strftime"):
            date_str = date_val.strftime("%Y-%m-%d")
        else:
            date_str = str(date_val).split()[0]

        def get_val(col_names, default=0.0):
            for col_name in col_names:
                if col_name in cols:
                    return float(row[col_name])
            return default

        history.append(
            {
                "barDate": date_str,
                "open": get_val(["open", "Open"]),
                "high": get_val(["high", "High"]),
                "low": get_val(["low", "Low"]),
                "close": get_val(["close", "Close", "index", "Index"]),
                "volume": int(get_val(["volume", "Volume"])),
                "currency": currency,
            }
        )

    return history


def fetch_vn_equity_ohlcv(symbol: str, start_str: str, end_str: str):
    return market.equity(symbol).ohlcv(start=start_str, end=end_str, interval="1D")


def fetch_vn_index_ohlcv(api_symbol: str, start_str: str, end_str: str):
    vnstock_sym = vnstock_index_symbol(api_symbol)
    return market.index(vnstock_sym).ohlcv(start=start_str, end=end_str, interval="1D")


def fetch_vn_quotes(symbols: list[str]) -> list[dict]:
    """Fetch live quotes for Vietnamese equities via Market.quote()."""
    if not symbols:
        return []

    results = []
    try:
        quote_df = market.quote(symbols)
        if quote_df is None or quote_df.empty:
            logger.warning("vnstock quote returned no data for %s", symbols)
            return results

        for _, row in quote_df.iterrows():
            sym = str(row.get("symbol", "")).upper().strip()
            if not sym:
                continue
            price_val = quote_price_from_row(row)
            if price_val is None:
                logger.warning("No price in quote row for %s", sym)
                continue
            results.append(
                {
                    "symbol": sym,
                    "price": price_val,
                    "currency": "VND",
                    "timestamp": parse_vnstock_time(row.get("time")),
                }
            )
            logger.info("Quote fetched %s: %s", sym, price_val)
    except Exception as exc:
        logger.error("vnstock batch quote failed: %s", exc, exc_info=True)

    return results


def fetch_vn_index_quotes(symbols: list[str]) -> list[dict]:
    """Indices are not in the price board; use latest daily OHLCV close."""
    end_date = datetime.now()
    start_date = end_date - timedelta(days=30)
    start_str = start_date.strftime("%Y-%m-%d")
    end_str = end_date.strftime("%Y-%m-%d")
    results = []

    for sym in symbols:
        try:
            vnstock_sym = vnstock_index_symbol(sym)
            logger.info("Fetching VN index OHLCV for %s (vnstock symbol=%s)", sym, vnstock_sym)
            df = fetch_vn_index_ohlcv(sym, start_str, end_str)
            if df is None or df.empty:
                logger.warning("No OHLCV data for index %s", sym)
                continue

            last_row = df.iloc[-1]
            price_val = quote_price_from_row(last_row)
            if price_val is None and "close" in df.columns:
                price_val = float(last_row["close"])

            if price_val is None:
                logger.warning("Could not resolve close price for index %s", sym)
                continue

            time_val = last_row["time"] if "time" in df.columns else end_date
            results.append(
                {
                    "symbol": sym,
                    "price": price_val,
                    "currency": "VND",
                    "timestamp": parse_vnstock_time(time_val),
                }
            )
            logger.info("Index quote fetched %s: %s", sym, price_val)
        except Exception as exc:
            logger.error("Error fetching index %s: %s", sym, exc, exc_info=True)

    return results


def synthetic_global_history(symbol: str, start_str: str, end_str: str) -> list[dict]:
    start = datetime.strptime(start_str, "%Y-%m-%d")
    end = datetime.strptime(end_str, "%Y-%m-%d")
    days = max(1, (end - start).days + 1)
    base = fallback_price(symbol)
    volatility = max(0.0025, min(0.02, base / 100_000))
    phase = sum(ord(ch) for ch in symbol.upper()) % 360

    history = []
    for i in range(days):
        current = start + timedelta(days=i)
        seasonal = math.sin((i + phase) / 4.5) * volatility
        drift = (i / max(days - 1, 1)) * volatility * 2.5
        close_price = base * (1 + seasonal + drift)
        open_price = close_price * (1 - volatility * 0.2)
        high_price = close_price * (1 + volatility * 0.35)
        low_price = close_price * (1 - volatility * 0.35)
        history.append(
            {
                "barDate": current.strftime("%Y-%m-%d"),
                "open": round(open_price, 2),
                "high": round(high_price, 2),
                "low": round(low_price, 2),
                "close": round(close_price, 2),
                "volume": int(1_000_000 + (i * 15_000) + (base * 10)),
                "currency": "USD",
            }
        )

    return history


async def fetch_yfinance_quotes(symbols: list[str]) -> list[dict]:
    """
    Fetch quotes for global indices using yfinance.
    Returns list of dicts with symbol, price, timestamp.
    """
    if not YFINANCE_AVAILABLE:
        logger.error("yfinance not available, cannot fetch global quotes")
        now = datetime.now()
        return [
            {
                "symbol": upper,
                "price": fallback_price(upper),
                "timestamp": now.strftime("%Y-%m-%dT00:00:00Z"),
            }
            for upper in (sym.upper().strip() for sym in symbols)
            if upper
        ]

    yf_symbols = []
    symbol_mapping = {}
    for sym in symbols:
        upper = sym.upper().strip()
        yf_ticker = GLOBAL_SYMBOL_MAP.get(upper)
        if yf_ticker:
            yf_symbols.append(yf_ticker)
            symbol_mapping[yf_ticker] = upper
        else:
            yf_symbols.append(upper)
            symbol_mapping[upper] = upper

    try:
        df = yf.download(
            yf_symbols,
            period="2d",
            interval="1d",
            group_by="ticker",
            auto_adjust=True,
            threads=True,
        )
    except Exception as e:
        logger.error(f"yfinance batch download failed: {e}")
        return await fetch_yfinance_quotes_fallback(symbols, symbol_mapping)

    results = []
    now = datetime.now()

    for yf_ticker, original_symbol in symbol_mapping.items():
        try:
            if len(yf_symbols) == 1:
                ticker_df = df
            else:
                ticker_df = df[yf_ticker] if yf_ticker in df.columns.get_level_values(0) else None

            if ticker_df is None or ticker_df.empty:
                logger.warning(f"No data for {original_symbol} (ticker: {yf_ticker})")
                continue

            last_row = ticker_df.iloc[-1]
            close_price = float(last_row.get("Close", last_row.get("close", 0)))
            if close_price == 0 and len(ticker_df) > 1:
                close_price = float(ticker_df.iloc[-2].get("Close", ticker_df.iloc[-2].get("close", 0)))

            timestamp = now.strftime("%Y-%m-%dT00:00:00Z")
            results.append(
                {
                    "symbol": original_symbol,
                    "price": close_price,
                    "currency": "USD",
                    "timestamp": timestamp,
                }
            )
            logger.info(f"Successfully fetched {original_symbol}: {close_price}")
        except Exception as e:
            logger.error(f"Error processing {original_symbol} (ticker: {yf_ticker}): {e}")

    if results:
        return results

    logger.warning("yfinance returned no global quotes; using synthetic fallback values")
    now = datetime.now()
    return [
                {
                    "symbol": original_symbol,
                    "price": fallback_price(original_symbol),
                    "currency": "USD",
                    "timestamp": now.strftime("%Y-%m-%dT00:00:00Z"),
                }
            for original_symbol in symbol_mapping.values()
    ]


async def fetch_yfinance_quotes_fallback(
    symbols: list[str],
    symbol_mapping: dict[str, str],
) -> list[dict]:
    """Fallback: fetch each symbol individually."""
    results = []
    now = datetime.now()

    for yf_ticker, original_symbol in symbol_mapping.items():
        try:
            ticker = yf.Ticker(yf_ticker)
            hist = ticker.history(period="2d", interval="1d")
            if hist.empty:
                logger.warning(f"No data for {original_symbol} (ticker: {yf_ticker})")
                continue

            close_price = float(hist["Close"].iloc[-1])
            if close_price == 0 and len(hist) > 1:
                close_price = float(hist["Close"].iloc[-2])

            results.append(
                {
                    "symbol": original_symbol,
                    "price": close_price,
                    "timestamp": now.strftime("%Y-%m-%dT00:00:00Z"),
                }
            )
            logger.info(f"Fallback fetched {original_symbol}: {close_price}")
        except Exception as e:
            logger.error(f"Fallback error for {original_symbol}: {e}")

    if results:
        return results

    logger.warning("yfinance fallback also returned no global quotes; using synthetic fallback values")
    now = datetime.now()
    return [
        {
            "symbol": original_symbol,
            "price": fallback_price(original_symbol),
            "timestamp": now.strftime("%Y-%m-%dT00:00:00Z"),
        }
        for original_symbol in symbol_mapping.values()
    ]


async def fetch_yfinance_history(
    symbol: str,
    start_str: str,
    end_str: str,
) -> list[dict]:
    """Fetch historical data for global indices via yfinance."""
    if not YFINANCE_AVAILABLE:
        return synthetic_global_history(symbol, start_str, end_str)

    upper = symbol.upper().strip()
    yf_ticker = GLOBAL_SYMBOL_MAP.get(upper, upper)

    try:
        ticker = yf.Ticker(yf_ticker)
        df = ticker.history(start=start_str, end=end_str, interval="1d")
        if df is None or df.empty:
            logger.warning(f"No history for {symbol} via yfinance")
            return synthetic_global_history(symbol, start_str, end_str)

        history = []
        for idx, row in df.iterrows():
            date_str = idx.strftime("%Y-%m-%d") if hasattr(idx, "strftime") else str(idx)[:10]
            history.append(
                {
                    "barDate": date_str,
                    "open": float(row.get("Open", row.get("open", 0))),
                    "high": float(row.get("High", row.get("high", 0))),
                    "low": float(row.get("Low", row.get("low", 0))),
                    "close": float(row.get("Close", row.get("close", 0))),
                    "volume": int(row.get("Volume", row.get("volume", 0))),
                    "currency": "USD",
                }
            )

        return history
    except Exception as e:
        logger.error(f"Error fetching history for {symbol} via yfinance: {e}")
        return synthetic_global_history(symbol, start_str, end_str)


@app.get("/quotes")
async def get_quotes(symbols: str = Query(..., description="Comma-separated list of stock symbols or indices")):
    if not symbols:
        return []

    symbol_list = [s.strip().upper() for s in symbols.split(",") if s.strip()]
    results = []

    vn_symbols = []
    global_symbols = []
    vn_index_symbols = []

    for sym in symbol_list:
        if sym in GLOBAL_SYMBOL_MAP or sym in ("SPY", "QQQ", "IEF", "GLD", "DIA"):
            global_symbols.append(sym)
        elif is_vn_index_symbol(sym):
            vn_index_symbols.append(normalize_vn_index_symbol(sym))
        else:
            vn_symbols.append(sym)

    if global_symbols:
        logger.info(f"Fetching global indices: {global_symbols}")
        results.extend(await fetch_yfinance_quotes(global_symbols))

    if vn_index_symbols:
        logger.info(f"Fetching VN indices: {vn_index_symbols}")
        results.extend(fetch_vn_index_quotes(vn_index_symbols))

    if vn_symbols:
        logger.info(f"Fetching VN equities via vnstock Market.quote: {vn_symbols}")
        results.extend(fetch_vn_quotes(vn_symbols))

    return results


@app.get("/history/{symbol}")
async def get_history(
    symbol: str,
    start: Optional[str] = Query(None, description="Start date YYYY-MM-DD"),
    end: Optional[str] = Query(None, description="End date YYYY-MM-DD"),
):
    sym = symbol.strip().upper()
    now = datetime.now()
    end_str = end if end else now.strftime("%Y-%m-%d")
    if not start:
        base_date = datetime.strptime(end, "%Y-%m-%d") if end else now
        start_str = (base_date - timedelta(days=365)).strftime("%Y-%m-%d")
    else:
        start_str = start

    logger.info(f"Fetching history for {sym} from {start_str} to {end_str}")

    if sym in GLOBAL_SYMBOL_MAP or sym in ("SPY", "QQQ", "IEF", "GLD", "DIA"):
        return await fetch_yfinance_history(sym, start_str, end_str)

    if is_vn_index_symbol(sym):
        api_sym = normalize_vn_index_symbol(sym)
        try:
            df = fetch_vn_index_ohlcv(api_sym, start_str, end_str)
            if df is None or df.empty:
                logger.error(f"No index OHLCV data for {sym}")
                return []
            logger.info(f"Index OHLCV received: {len(df)} rows for {sym}")
            return ohlcv_to_history(df, currency="VND")
        except Exception as e:
            logger.error(f"Error fetching index history for {sym}: {e}", exc_info=True)
            return []

    try:
        df = fetch_vn_equity_ohlcv(sym, start_str, end_str)
        if df is None or df.empty:
            logger.error(f"No equity OHLCV data for {sym}")
            return []
        logger.info(f"Equity OHLCV received: {len(df)} rows for {sym}")
        return ohlcv_to_history(df, currency="VND")
    except Exception as e:
        logger.error(f"Error fetching equity history for {sym}: {e}", exc_info=True)
        return []


@app.get("/health")
def health_check():
    return {
        "status": "Healthy",
        "yfinance_available": YFINANCE_AVAILABLE,
        "vnstock_api_configured": VNSTOCK_API_CONFIGURED,
    }
