from fastapi import FastAPI, Query
from vnstock import Quote
from datetime import datetime, timedelta
import logging

logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

app = FastAPI(title="VnStock Microservice")

@app.get("/quotes")
async def get_quotes(symbols: str = Query(..., description="Comma-separated list of stock symbols")):
    if not symbols:
        return []

    symbol_list = [s.strip().upper() for s in symbols.split(",") if s.strip()]
    results = []

    # Get data for the last 30 days to ensure we capture the most recent trading day
    end_date = datetime.now()
    start_date = end_date - timedelta(days=30)
    
    start_str = start_date.strftime("%Y-%m-%d")
    end_str = end_date.strftime("%Y-%m-%d")

    for sym in symbol_list:
        try:
            logger.info(f"Fetching data for {sym}")
            quote = Quote(source="vci", symbol=sym)
            df = quote.history(start=start_str, end=end_str, interval="1D")
            
            if df is not None and not df.empty:
                logger.info(f"Data received for {sym}. Columns: {df.columns.tolist()}")
                last_row = df.iloc[-1]
                logger.info(f"Last row for {sym}: {last_row.to_dict()}")
                
                # In some versions of vnstock, columns might be different or indices might be dates
                # Check for 'time' or 'date' or index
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
                    # Convert to standard format
                    if isinstance(time_val, str):
                        try:
                            # Try common formats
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
                    logger.warning(f"Could not find required fields for {sym}. Time: {time_val}, Price: {price_val}")
            else:
                logger.warning(f"No data returned for {sym}")
                
        except Exception as e:
            logger.error(f"Error fetching data for {sym}: {e}", exc_info=True)

    return results

@app.get("/history/{symbol}")
async def get_history(
    symbol: str, 
    start: str = Query(None, description="Start date YYYY-MM-DD"), 
    end: str = Query(None, description="End date YYYY-MM-DD")
):
    sym = symbol.strip().upper()
    try:
        # Use 'vci' as primary because it's confirmed working in get_quotes
        # Fallback to 'kbs' or 'dnse' if needed
        sources = ["vci", "kbs", "dnse"]
        df = None
        
        # Calculate dates
        now = datetime.now()
        end_str = end if end else now.strftime("%Y-%m-%d")
        if not start:
            if end:
                base_date = datetime.strptime(end, "%Y-%m-%d")
            else:
                base_date = now
            start_str = (base_date - timedelta(days=365)).strftime("%Y-%m-%d")
        else:
            start_str = start

        logger.info(f"Fetching history for {sym} from {start_str} to {end_str}")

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
    return {"status": "Healthy"}
