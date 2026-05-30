import { describe, expect, it } from "vitest";
import {
  computeAumPeriodGrowth,
  DASHBOARD_CHART_MAX_MONTHS,
  filterChartDataByRange,
  formatAumCompact,
  formatGrowthPct,
  monthsForDashboardChartRange,
  resolveDashboardCurrency,
  sumActiveAum,
} from "./aum";

describe("formatAumCompact", () => {
  it("formats VND with compact notation for large values", () => {
    expect(formatAumCompact(12_319_150_000, "VND")).toContain("₫");
    expect(formatAumCompact(12_319_150_000, "VND")).not.toContain("$");
  });

  it("formats USD without mislabeling VND amounts", () => {
    expect(formatAumCompact(16_913_250, "USD")).toContain("$");
  });
});

describe("computeAumPeriodGrowth", () => {
  it("skips near-zero baseline runs that inflate growth percentages", () => {
    const growth = computeAumPeriodGrowth([
      { date: "2026-05-10", totalAum: 202_400 },
      { date: "2026-05-11", totalAum: 196_350 },
      { date: "2026-05-20", totalAum: 7_660_740_000 },
      { date: "2026-05-30", totalAum: 12_319_150_000 },
    ]);

    expect(growth).not.toBeNull();
    expect(growth?.baselineDate).toBe("2026-05-20");
    expect(growth?.pct).toBeCloseTo(60.8, 0);
  });

  it("returns null when there is insufficient history", () => {
    expect(computeAumPeriodGrowth([])).toBeNull();
    expect(
      computeAumPeriodGrowth([{ date: "2026-05-30", totalAum: 0 }]),
    ).toBeNull();
  });
});

describe("dashboard fund aggregation", () => {
  it("sums only active funds in the resolved currency", () => {
    const currency = resolveDashboardCurrency([
      {
        fundId: "A",
        name: "Fund A",
        currency: "VND",
        nav: 1,
        navDate: "2026-05-30",
        aum: 10_000,
        status: "active",
      },
      {
        fundId: "B",
        name: "Fund B",
        currency: "USD",
        nav: 1,
        navDate: "2026-05-30",
        aum: 99_000,
        status: "active",
      },
    ]);

    expect(currency).toBe("USD");
    expect(sumActiveAum(
      [
        {
          fundId: "A",
          name: "Fund A",
          currency: "VND",
          nav: 1,
          navDate: "2026-05-30",
          aum: 10_000,
          status: "active",
        },
        {
          fundId: "B",
          name: "Fund B",
          currency: "USD",
          nav: 1,
          navDate: "2026-05-30",
          aum: 99_000,
          status: "active",
        },
      ],
      currency,
    )).toBe(99_000);
  });
});

describe("filterChartDataByRange", () => {
  const sampleData = [
    { date: "2025-11-01", totalAum: 1_000_000 },
    { date: "2026-01-15", totalAum: 2_000_000 },
    { date: "2026-05-30", totalAum: 3_000_000 },
  ];
  const now = new Date("2026-05-30T12:00:00Z");

  it("returns all points for MAX", () => {
    expect(filterChartDataByRange(sampleData, "MAX", now)).toHaveLength(3);
  });

  it("limits 6M range to recent points", () => {
    const filtered = filterChartDataByRange(sampleData, "6M", now);
    expect(filtered.map((point) => point.date)).toEqual([
      "2026-01-15",
      "2026-05-30",
    ]);
  });

  it("limits 1Y range to the last twelve months", () => {
    const filtered = filterChartDataByRange(sampleData, "1Y", now);
    expect(filtered.map((point) => point.date)).toEqual([
      "2025-11-01",
      "2026-01-15",
      "2026-05-30",
    ]);
  });
});

describe("monthsForDashboardChartRange", () => {
  it("maps UI ranges to API month windows", () => {
    expect(monthsForDashboardChartRange("6M")).toBe(6);
    expect(monthsForDashboardChartRange("1Y")).toBe(12);
    expect(monthsForDashboardChartRange("MAX")).toBe(DASHBOARD_CHART_MAX_MONTHS);
  });
});

describe("formatGrowthPct", () => {
  it("prefixes positive values with a plus sign", () => {
    expect(formatGrowthPct(12.345)).toBe("+12.3%");
    expect(formatGrowthPct(-4.2)).toBe("-4.2%");
  });
});
