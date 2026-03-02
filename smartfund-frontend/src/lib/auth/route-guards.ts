const protectedPrefixes = ["/dashboard", "/profile", "/ekyc", "/balances"];

export function isProtectedPath(pathname: string): boolean {
  return protectedPrefixes.some(
    (prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`),
  );
}
