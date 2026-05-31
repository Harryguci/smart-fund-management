import { describe, it, expect, vi, beforeEach } from "vitest";
import { getFundsSummary, getNetFlowsOverview } from "@/lib/api/admin/funds";
import { getFundFlows } from "@/lib/api/admin/flows";
import {
  getComplianceBreaches,
  postComplianceAction,
} from "@/lib/api/admin/compliance";
import { getAuditStream } from "@/lib/api/admin/audit";
import type {
  ComplianceActionRequest,
  ComplianceBreachFilters,
  AuditStreamFilters,
  FundFlowsFilters,
} from "@/lib/api/admin/types";

vi.mock("@/lib/api/http", () => ({
  apiRequest: vi.fn(),
}));

import * as HttpModule from "@/lib/api/http";

const apiRequest = HttpModule.apiRequest as ReturnType<typeof vi.fn>;

const ACCESS_TOKEN = "test-access-token";

beforeEach(() => {
  apiRequest.mockReset();
});

describe("admin funds APIs", () => {
  it("calls /api/admin/funds/summary", async () => {
    apiRequest.mockResolvedValueOnce([]);
    await getFundsSummary(ACCESS_TOKEN);
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/funds/summary", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("calls /api/admin/funds/net-flows-overview", async () => {
    apiRequest.mockResolvedValueOnce({});
    await getNetFlowsOverview(ACCESS_TOKEN);
    expect(apiRequest).toHaveBeenCalledWith("/api/admin/funds/net-flows-overview", {
      accessToken: ACCESS_TOKEN,
    });
  });

  it("builds flows query string from filters", async () => {
    apiRequest.mockResolvedValueOnce([]);
    const filters: FundFlowsFilters = {
      fromDate: "2026-03-01",
      toDate: "2026-03-05",
      fundId: "FUND-1",
      transactionType: "subscription",
      channel: "online",
    };

    await getFundFlows(ACCESS_TOKEN, filters);

    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/funds/flows?fromDate=2026-03-01&toDate=2026-03-05&fundId=FUND-1&transactionType=subscription&channel=online",
      { accessToken: ACCESS_TOKEN },
    );
  });
});

describe("admin compliance APIs", () => {
  it("builds breaches query from filters", async () => {
    apiRequest.mockResolvedValueOnce([]);
    const filters: ComplianceBreachFilters = {
      status: "open",
      severity: "high",
      fundId: "F-1",
      ruleCode: "LIMIT-001",
    };

    await getComplianceBreaches(ACCESS_TOKEN, filters);

    expect(apiRequest).toHaveBeenCalledWith(
      "/api/admin/compliance/breaches?status=open&severity=high&fundId=F-1&ruleCode=LIMIT-001",
      { accessToken: ACCESS_TOKEN },
    );
  });

  it("posts compliance actions to the correct path", async () => {
    apiRequest.mockResolvedValueOnce(undefined);
    const breachId = "breach-123";
    const payload: ComplianceActionRequest = {
      action: "approve",
      comment: "Looks good.",
    };

    await postComplianceAction(ACCESS_TOKEN, breachId, payload);

    expect(apiRequest).toHaveBeenCalledWith(
      `/api/admin/compliance/breaches/${encodeURIComponent(breachId)}/actions`,
      {
        accessToken: ACCESS_TOKEN,
        method: "POST",
        body: JSON.stringify(payload),
      },
    );
  });
});

describe("admin audit APIs", () => {
  it("builds audit stream query from filters", async () => {
    apiRequest.mockResolvedValueOnce([]);
    const filters: AuditStreamFilters = {
      fromDate: "2026-03-01",
      toDate: "2026-03-05",
      actor: "jane",
      userId: "user-1",
      action: "approve",
      entityType: "compliance",
      entityId: "breach-1",
      result: "Success",
      limit: 100,
      offset: 200,
    };

    await getAuditStream(ACCESS_TOKEN, filters);

    expect(apiRequest).toHaveBeenCalledWith(
      "/api/audit/stream?fromDate=2026-03-01&toDate=2026-03-05&actor=jane&userId=user-1&action=approve&entityType=compliance&entityId=breach-1&result=Success&limit=100&offset=200",
      { accessToken: ACCESS_TOKEN },
    );
  });
});

