export const DEFAULT_SENTIMENT_SYMBOL = "VNINDEX";

export const DEFAULT_SENTIMENT_PRESETS = [
  "VNINDEX",
  "VN30",
  "FPT",
  "MWG",
  "VCB",
  "VIC",
];

/** Tickers shown on the public landing sentiment section */
export const PUBLIC_LANDING_SENTIMENT_TICKERS: Array<{
  symbol: string;
  label: string;
}> = [
  { symbol: "VNINDEX", label: "VN-Index" },
  { symbol: "FPT", label: "FPT" },
  { symbol: "VIC", label: "Vingroup" },
  { symbol: "VCB", label: "Vietcombank" },
  { symbol: "MWG", label: "Thế Giới Di Động" },
  { symbol: "VN30", label: "VN30" },
];

export const DEFAULT_SENTIMENT_TOPICS = [
  "GOLD",
  "COINS",
  "REAL_ESTATE",
];
