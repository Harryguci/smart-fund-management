import os

from vnstock import Market, register_user

api_key = os.environ.get("VNSTOCK_API_KEY", "").strip()
if api_key:
    os.environ["VNSTOCK_API_KEY"] = api_key
    register_user(api_key=api_key)

market = Market()

try:
    df = market.equity("FPT").ohlcv(start="2024-01-01", end="2024-01-31", interval="1D")
    print("FPT OHLCV columns:", df.columns.tolist())
    print("FPT OHLCV head:", df.head(1))
except Exception as e:
    print("FPT OHLCV error:", e)

try:
    quote = market.quote("FPT")
    print("FPT quote columns:", quote.columns.tolist())
    print("FPT quote:", quote.head(1))
except Exception as e:
    print("FPT quote error:", e)
