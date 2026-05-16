/** UUID when Web Crypto is available (secure context); fallback for HTTP / older browsers. */
export function randomId(): string {
  return (
    globalThis.crypto?.randomUUID?.() ??
    `${Date.now()}-${Math.random().toString(36).slice(2, 11)}`
  );
}
