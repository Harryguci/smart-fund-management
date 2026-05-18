import { describe, expect, it } from "vitest";
import {
  antdMoneyFormatter,
  antdMoneyParser,
  formatMoneyDisplay,
  parseMoneyInput,
  sanitizeMoneyRawInput,
} from "./money-input";

describe("money-input", () => {
  it("formats integers with grouping separators", () => {
    expect(formatMoneyDisplay(1000000)).toBe("1,000,000");
    expect(formatMoneyDisplay("1000000")).toBe("1,000,000");
  });

  it("preserves trailing decimal while typing", () => {
    expect(formatMoneyDisplay("1234.")).toBe("1,234.");
    expect(formatMoneyDisplay("1234.5")).toBe("1,234.5");
  });

  it("parses formatted input back to raw", () => {
    expect(parseMoneyInput("1,000,000")).toBe("1000000");
    expect(parseMoneyInput("1,234.56")).toBe("1234.56");
  });

  it("strips non-numeric characters when decimals disabled", () => {
    expect(sanitizeMoneyRawInput("1,234.56", false)).toBe("123456");
  });

  it("supports ant design formatter/parser", () => {
    expect(antdMoneyFormatter(2500000)).toBe("2,500,000");
    expect(antdMoneyParser("2,500,000")).toBe("2500000");
  });
});
