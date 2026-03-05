import http from "k6/http";
import { check, sleep } from "k6";

export const options = {
  vus: 10,
  duration: "30s",
};

const BASE_URL = __ENV.BASE_URL || "http://localhost:5050"; // ApiGateway default HTTP
const SYMBOLS = (__ENV.SYMBOLS || "AAPL,MSFT,TSLA").split(",");
const TOKEN = __ENV.TOKEN || ""; // JWT access token (FinanceAdminOnly)

export default function () {
  const symbols = SYMBOLS.join(",");
  const url = `${BASE_URL}/api/market-data/v1/quotes?symbols=${encodeURIComponent(symbols)}`;

  const res = http.get(url, {
    headers: {
      "Content-Type": "application/json",
      ...(TOKEN ? { Authorization: `Bearer ${TOKEN}` } : {}),
    },
  });

  check(res, {
    "status is 200": (r) => r.status === 200,
    "returns array": (r) => {
      try {
        const parsed = r.json();
        return Array.isArray(parsed);
      } catch {
        return false;
      }
    },
  });

  sleep(0.2);
}

