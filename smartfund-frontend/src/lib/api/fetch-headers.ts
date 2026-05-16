/** Headers for browser fetch to API gateway (ngrok free tier needs skip-browser-warning). */
export function buildApiFetchHeaders(
  baseUrl: string,
  extra?: Record<string, string>,
): Record<string, string> {
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...extra,
  };

  if (baseUrl.includes("ngrok")) {
    headers["ngrok-skip-browser-warning"] = "true";
  }

  return headers;
}
