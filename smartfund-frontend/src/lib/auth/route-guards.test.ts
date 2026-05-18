import { describe, expect, it } from "vitest";
import { isProtectedPath } from "@/lib/auth/route-guards";

describe("isProtectedPath", () => {
  it("returns true for protected roots", () => {
    expect(isProtectedPath("/dashboard")).toBe(true);
    expect(isProtectedPath("/profile")).toBe(true);
  });

  it("returns true for protected nested routes", () => {
    expect(isProtectedPath("/ekyc/review/123")).toBe(true);
    expect(isProtectedPath("/balances/history")).toBe(true);
    expect(isProtectedPath("/reports/2026")).toBe(true);
  });

  it("returns false for public/auth routes", () => {
    expect(isProtectedPath("/")).toBe(false);
    expect(isProtectedPath("/auth/signin")).toBe(false);
  });
});
