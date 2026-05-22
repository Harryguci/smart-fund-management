import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("@/lib/env/client", () => ({
  getClientEnv: vi.fn(() => ({
    NEXT_PUBLIC_AUTH_AUTHORITY: "https://localhost:44301",
    NEXT_PUBLIC_CLIENT_ID: "InvestorPortal_App",
    NEXT_PUBLIC_API_URL: "https://localhost:5000",
  })),
}));

vi.mock("@/lib/env/server", () => ({
  getServerEnv: vi.fn(() => ({
    NEXTAUTH_URL: "http://localhost:3000",
    NEXTAUTH_SECRET: "test-secret-16chars",
    NEXT_PUBLIC_AUTH_AUTHORITY: "https://localhost:44301",
    NEXT_PUBLIC_CLIENT_ID: "InvestorPortal_App",
    AUTH_CLIENT_SECRET: "secret",
    AUTH_ACCEPT_SELF_SIGNED_CERTS: "true",
    NEXT_PUBLIC_API_URL: "https://localhost:5000",
  })),
}));

describe("getApiBaseUrl", () => {
  const originalNodeEnv = process.env.NODE_ENV;

  beforeEach(() => {
    vi.resetModules();
    process.env.NODE_ENV = "development";
    delete process.env.FORCE_API_HTTPS;
  });

  afterEach(() => {
    process.env.NODE_ENV = originalNodeEnv;
    delete process.env.FORCE_API_HTTPS;
  });

  it("rewrites local dev https gateway to http", async () => {
    const { getApiBaseUrl } = await import("./base-url");
    expect(getApiBaseUrl()).toBe("http://localhost:5000");
  });

  it("keeps https when FORCE_API_HTTPS is set", async () => {
    process.env.FORCE_API_HTTPS = "true";
    const { getApiBaseUrl } = await import("./base-url");
    expect(getApiBaseUrl()).toBe("https://localhost:5000");
  });

  it("does not rewrite non-local URLs", async () => {
    const { getClientEnv } = await import("@/lib/env/client");
    vi.mocked(getClientEnv).mockReturnValue({
      NEXT_PUBLIC_AUTH_AUTHORITY: "https://api.example.com",
      NEXT_PUBLIC_CLIENT_ID: "InvestorPortal_App",
      NEXT_PUBLIC_API_URL: "https://api.example.com",
    });

    const { getApiBaseUrl } = await import("./base-url");
    expect(getApiBaseUrl()).toBe("https://api.example.com");
  });
});
