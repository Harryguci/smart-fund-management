import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("@/lib/api/http", () => ({
  apiRequest: vi.fn(),
}));

vi.mock("@/lib/env/client", () => ({
  getClientEnv: () => ({
    NEXT_PUBLIC_API_URL: "https://localhost:5000",
  }),
}));

import * as HttpModule from "@/lib/api/http";
import { postFundRagQuery } from "@/lib/api/admin/ai";

const apiRequest = HttpModule.apiRequest as ReturnType<typeof vi.fn>;

describe("admin ai api", () => {
  beforeEach(() => {
    apiRequest.mockReset();
  });

  it("sends context payload when querying rag", async () => {
    apiRequest.mockResolvedValueOnce({ answer: "ok", confidence: 0.9, sources: [] });
    await postFundRagQuery("FUND-01", "What changed?", "token", {
      portfolioId: "PORT-01",
      symbols: ["AAPL", "MSFT"],
      view: "holdings",
    });
    expect(apiRequest).toHaveBeenCalledWith("/api/rag/v1/funds/FUND-01/query", {
      accessToken: "token",
      method: "POST",
      timeoutMs: 3_600_000,
      body: JSON.stringify({
        question: "What changed?",
        context: { portfolioId: "PORT-01", symbols: ["AAPL", "MSFT"], view: "holdings" },
        language: "vi",
        useWebSearch: false,
      }),
    });
  });
});
