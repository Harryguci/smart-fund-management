import { describe, expect, it } from "vitest";
import { parseAuditDetails } from "@/lib/api/admin/audit-details";

describe("parseAuditDetails", () => {
  it("extracts metadata from json details", () => {
    const details = parseAuditDetails(
      JSON.stringify({
        sourceService: "ComplianceService",
        correlationId: "cid-1",
        comment: "Reviewed",
      }),
    );

    expect(details).toEqual({
      fields: {
        sourceService: "ComplianceService",
        correlationId: "cid-1",
        comment: "Reviewed",
      },
      sourceService: "ComplianceService",
      correlationId: "cid-1",
    });
  });

  it("falls back to raw text for non-json details", () => {
    const details = parseAuditDetails("plain text");

    expect(details).toEqual({
      fields: {},
      rawText: "plain text",
    });
  });
});
