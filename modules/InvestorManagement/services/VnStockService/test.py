from vnstock import Quote

try:
    quote = Quote(source="vci", symbol="FPT")
    df = quote.history(length="1Y", interval="1D")
    print("VCI Columns:", df.columns.tolist())
    print("VCI Head:", df.head(1))
except Exception as e:
    print("VCI Error:", e)

try:
    quote = Quote(source="kbs", symbol="FPT")
    df = quote.history(length="1Y", interval="1D")
    print("KBS Columns:", df.columns.tolist())
    print("KBS Head:", df.head(1))
except Exception as e:
    print("KBS Error:", e)
