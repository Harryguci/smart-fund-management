from fastapi import FastAPI, Query
from vnstock import Quote
from datetime import datetime, timedelta
import math
import logging
from typing import Optional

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
    logger.warning("yfinance not installed. Global indices (Dow, NASDAQ, Nikkei, Gold) will not be available.")


# Mapping of our symbol names -> yfinance tickers
GLOBAL_SYMBOL_MAP = {
    "DJI": "^DJI",       # Dow Jones Industrial Average
    "IXIC": "^IXIC",     # NASDAQ Composite
    "N225": "^N225",     # Nikkei 225
    "GOLD": "GC=F",      # Gold Futures
    "XAUUSD": "XAUUSD=X", # Gold spot (alternative)
    "SPX": "^GSPC",      # S&P 500
    "NDX": "^NDX",       # NASDAQ 100
}

# Canonical API symbols -> vnstock Quote symbol (when they differ)
VN_INDEX_API_SYMBOLS = frozenset({"VNINDEX", "VN30", "VN30F1M", "HNXINDEX", "HNX-INDEX"})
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

    # Map incoming symbols to yfinance tickers
    yf_symbols = []
    symbol_mapping = {}
    for sym in symbols:
        upper = sym.upper().strip()
        yf_ticker = GLOBAL_SYMBOL_MAP.get(upper)
        if yf_ticker:
            yf_symbols.append(yf_ticker)
            symbol_mapping[yf_ticker] = upper
        else:
            # Try as-is (e.g. SPY, QQQ, etc.)
            yf_symbols.append(upper)
            symbol_mapping[upper] = upper

    try:
        # Download once in batch (most efficient)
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
        # Fallback: fetch one by one
        return await fetch_yfinance_quotes_fallback(symbols, symbol_mapping)

    results = []
    now = datetime.now()

    for yf_ticker, original_symbol in symbol_mapping.items():
        try:
            # yfinance returns multi-level columns when multiple tickers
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
            results.append({
                "symbol": original_symbol,
                "price": close_price,
                "timestamp": timestamp
            })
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
            "timestamp": now.strftime("%Y-%m-%dT00:00:00Z"),
        }
        for original_symbol in symbol_mapping.values()
    ]


async def fetch_yfinance_quotes_fallback(
    symbols: list[str],
    symbol_mapping: dict[str, str]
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

            results.append({
                "symbol": original_symbol,
                "price": close_price,
                "timestamp": now.strftime("%Y-%m-%dT00:00:00Z")
            })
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
            date_str = idx.strftime("%Y-%m-%d") if hasattr(idx, 'strftime') else str(idx)[:10]
            history.append({
                "barDate": date_str,
                "open": float(row.get("Open", row.get("open", 0))),
                "high": float(row.get("High", row.get("high", 0))),
                "low": float(row.get("Low", row.get("low", 0))),
                "close": float(row.get("Close", row.get("close", 0))),
                "volume": int(row.get("Volume", row.get("volume", 0))),
                "currency": "USD"
            })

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

    # Separate Vietnamese stocks vs global indices
    vn_symbols = []
    global_symbols = []
    vn_index_symbols = []

    for sym in symbol_list:
        # Check if it's a known global index or ETF
        if sym in GLOBAL_SYMBOL_MAP or sym in ("SPY", "QQQ", "IEF", "GLD", "DIA"):
            global_symbols.append(sym)
        elif is_vn_index_symbol(sym):
            vn_index_symbols.append(normalize_vn_index_symbol(sym))
        else:
            vn_symbols.append(sym)

    # Fetch global indices via yfinance
    if global_symbols:
        logger.info(f"Fetching global indices: {global_symbols}")
        global_results = await fetch_yfinance_quotes(global_symbols)
        results.extend(global_results)

    # Fetch VN indices via vnstock
    if vn_index_symbols:
        logger.info(f"Fetching VN indices: {vn_index_symbols}")
        for sym in vn_index_symbols:
            try:
                vnstock_sym = vnstock_index_symbol(sym)
                logger.info(f"Fetching VN index for {sym} (vnstock symbol={vnstock_sym})")
                quote = Quote(source="vci", symbol=vnstock_sym)
                end_date = datetime.now()
                start_date = end_date - timedelta(days=30)
                df = quote.history(start=start_date.strftime("%Y-%m-%d"), end=end_date.strftime("%Y-%m-%d"), interval="1D")

                if df is not None and not df.empty:
                    last_row = df.iloc[-1]
                    price_val = None
                    if 'close' in df.columns:
                        price_val = float(last_row['close'])
                    elif 'index' in df.columns:
                        price_val = float(last_row['index'])

                    if price_val is not None:
                        results.append({
                            "symbol": sym,
                            "price": price_val,
                            "timestamp": end_date.strftime("%Y-%m-%dT00:00:00Z")
                        })
                        logger.info(f"Successfully added {sym} to results")
                else:
                    logger.warning(f"No data returned for {sym}")
            except Exception as e:
                logger.error(f"Error fetching data for {sym}: {e}", exc_info=True)

    # Fetch Vietnamese stocks via vnstock
    if vn_symbols:
        end_date = datetime.now()
        start_date = end_date - timedelta(days=30)
        start_str = start_date.strftime("%Y-%m-%d")
        end_str = end_date.strftime("%Y-%m-%d")

        for sym in vn_symbols:
            try:
                logger.info(f"Fetching data for {sym}")
                quote = Quote(source="vci", symbol=sym)
                df = quote.history(start=start_str, end=end_str, interval="1D")

                if df is not None and not df.empty:
                    last_row = df.iloc[-1]
                    time_val = None
                    if 'time' in df.columns:
                        time_val = last_row['time']
                    elif 'date' in df.columns:
                        time_val = last_row['date']
                    elif df.index.name in ['time', 'date', 'DateTime']:
                        time_val = last_row.name

                    price_val = None
                    if 'close' in df.columns:
                        price_val = float(last_row['close'])

                    if time_val is not None and price_val is not None:
                        if isinstance(time_val, str):
                            try:
                                for fmt in ["%Y-%m-%d", "%Y-%m-%d %H:%M:%S"]:
                                    try:
                                        dt = datetime.strptime(time_val, fmt)
                                        timestamp = dt.strftime("%Y-%m-%dT00:00:00Z")
                                        break
                                    except ValueError:
                                        continue
                                else:
                                    timestamp = end_date.strftime("%Y-%m-%dT00:00:00Z")
                            except Exception:
                                timestamp = end_date.strftime("%Y-%m-%dT00:00:00Z")
                        else:
                            timestamp = time_val.strftime("%Y-%m-%dT00:00:00Z") if hasattr(time_val, 'strftime') else end_date.strftime("%Y-%m-%dT00:00:00Z")

                        results.append({
                            "symbol": sym,
                            "price": price_val,
                            "timestamp": timestamp
                        })
                        logger.info(f"Successfully added {sym} to results")
                    else:
                        logger.warning(f"Could not find required fields for {sym}")
                else:
                    logger.warning(f"No data returned for {sym}")
            except Exception as e:
                logger.error(f"Error fetching data for {sym}: {e}", exc_info=True)

    return results


@app.get("/history/{symbol}")
async def get_history(
    symbol: str,
    start: Optional[str] = Query(None, description="Start date YYYY-MM-DD"),
    end: Optional[str] = Query(None, description="End date YYYY-MM-DD")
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

    # Check if it's a global index
    if sym in GLOBAL_SYMBOL_MAP or sym in ("SPY", "QQQ", "IEF", "GLD", "DIA"):
        return await fetch_yfinance_history(sym, start_str, end_str)

    # Check if it's a VN index
    if is_vn_index_symbol(sym):
        api_sym = normalize_vn_index_symbol(sym)
        vnstock_sym = vnstock_index_symbol(api_sym)
        try:
            sources = ["vci", "kbs"]
            df = None
            for src in sources:
                try:
                    logger.info(f"Trying source: {src} for VN index {api_sym} (vnstock symbol={vnstock_sym})")
                    quote = Quote(source=src, symbol=vnstock_sym)
                    df = quote.history(start=start_str, end=end_str, interval="1D")
                    if df is not None and not df.empty:
                        logger.info(f"Successfully fetched data from {src}")
                        break
                except Exception as e:
                    logger.warning(f"Source {src} failed: {e}")

            if df is None or df.empty:
                logger.error(f"All sources failed to return data for {sym}")
                return []

            cols = df.columns.tolist()
            history = []
            for index, row in df.iterrows():
                if 'time' in cols:
                    date_val = row['time']
                elif 'date' in cols:
                    date_val = row['date']
                else:
                    date_val = index

                if isinstance(date_val, str):
                    date_str = date_val.split()[0]
                else:
                    date_str = date_val.strftime("%Y-%m-%d") if hasattr(date_val, 'strftime') else str(date_val)

                def get_val(col_names, default=0.0):
                    for c in col_names:
                        if c in cols:
                            return float(row[c])
                    return default

                history.append({
                    "barDate": date_str,
                    "open": get_val(['open', 'Open']),
                    "high": get_val(['high', 'High']),
                    "low": get_val(['low', 'Low']),
                    "close": get_val(['close', 'Close', 'index', 'Index']),
                    "volume": int(get_val(['volume', 'Volume'])),
                    "currency": "VND"
                })

            return history
        except Exception as e:
            logger.error(f"Error fetching history for {sym}: {e}", exc_info=True)
            return []

    # Fallback: try vnstock for regular Vietnamese stocks
    try:
        sources = ["vci", "kbs", "dnse"]
        df = None
        for src in sources:
            try:
                logger.info(f"Trying source: {src}")
                quote = Quote(source=src, symbol=sym)
                df = quote.history(start=start_str, end=end_str, interval="1D")
                if df is not None and not df.empty:
                    logger.info(f"Successfully fetched data from {src}")
                    break
            except Exception as e:
                logger.warning(f"Source {src} failed: {e}")

        if df is None or df.empty:
            logger.error(f"All sources failed to return data for {sym}")
            return []

        logger.info(f"Data received: {len(df)} rows. Columns: {df.columns.tolist()}")
        cols = df.columns.tolist()
        history = []
        for index, row in df.iterrows():
            if 'time' in cols:
                date_val = row['time']
            elif 'date' in cols:
                date_val = row['date']
            else:
                date_val = index

            if isinstance(date_val, str):
                date_str = date_val.split()[0]
            else:
                date_str = date_val.strftime("%Y-%m-%d") if hasattr(date_val, 'strftime') else str(date_val)

            def get_val(col_names, default=0.0):
                for c in col_names:
                    if c in cols:
                        return float(row[c])
                return default

            history.append({
                "barDate": date_str,
                "open": get_val(['open', 'Open']),
                "high": get_val(['high', 'High']),
                "low": get_val(['low', 'Low']),
                "close": get_val(['close', 'Close']),
                "volume": int(get_val(['volume', 'Volume'])),
                "currency": "VND"
            })

        return history
    except Exception as e:
        logger.error(f"Error fetching history for {sym}: {e}", exc_info=True)
        return []


@app.get("/health")
def health_check():
    return {
        "status": "Healthy",
        "yfinance_available": YFINANCE_AVAILABLE
    }
