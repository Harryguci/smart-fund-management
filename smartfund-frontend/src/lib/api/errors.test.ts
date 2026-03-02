import { describe, expect, it } from "vitest";
import { mapApiError } from "@/lib/api/errors";

describe("mapApiError", () => {
  it("maps auth errors", () => {
    expect(mapApiError(401)).toContain("expired");
    expect(mapApiError(403)).toContain("permission");
  });

  it("maps server errors", () => {
    expect(mapApiError(500)).toContain("temporarily unavailable");
  });

  it("maps generic errors", () => {
    expect(mapApiError(400)).toContain("request failed");
  });
});
