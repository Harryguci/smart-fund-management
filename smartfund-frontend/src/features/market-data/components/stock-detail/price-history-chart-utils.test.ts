import { describe, expect, it } from "vitest";
import {
  applyForecastOverlayToChartData,
  buildForecastTrailPoints,
  computeForecastScaleFactor,
  computeYDomain,
  isForecastCompatible,
  mergePoints,
  type ChartPoint,
} from "./price-history-chart-utils";
import type { PriceForecastResponse } from "@/lib/api/price-forecasting";

describe("price-history-chart-utils", () => {
  it("detects incompatible forecast scale", () => {
    expect(isForecastCompatible(100, 74800)).toBe(false);
    expect(isForecastCompatible(100, 105)).toBe(true);
  });

  it("computes scale factor for minor drift", () => {
    expect(computeForecastScaleFactor(102, 100)).toBeCloseTo(1.02);
  });

  it("keeps Y domain on candles when forecast is excluded", () => {
    const candles: ChartPoint[] = [
      {
        dateLabel: "2026-01-01",
        bodyRange: [90, 100],
        wickRange: [88, 102],
        actualClose: 100,
      },
    ];
    const forecastPoints: ChartPoint[] = [
      { dateLabel: "2026-02-01", liveForecastPrice: 74800 },
    ];

    const domain = computeYDomain(candles, forecastPoints, false);
    expect(domain.minLow).toBeGreaterThanOrEqual(88);
    expect(domain.maxHigh).toBeLessThanOrEqual(102);
  });

  it("extends Y domain when compatible forecast is included", () => {
    const candles: ChartPoint[] = [
      {
        dateLabel: "2026-01-01",
        bodyRange: [90, 100],
        wickRange: [88, 102],
        actualClose: 100,
      },
    ];
    const forecastPoints: ChartPoint[] = [
      { dateLabel: "2026-02-01", liveForecastPrice: 110 },
    ];

    const domain = computeYDomain(candles, forecastPoints, true);
    expect(domain.maxHigh).toBeGreaterThanOrEqual(110);
  });

  it("anchors forecast trail at last actual close", () => {
    const forecast: PriceForecastResponse = {
      symbol: "TEST",
      currentPrice: 100,
      predictions: [
        { date: "2026-06-10T00:00:00Z", predictedPrice: 101, confidenceLower: 99, confidenceUpper: 103 },
      ],
      modelVersion: "ensemble-v1",
      generatedAt: "2026-06-05T00:00:00Z",
      confidenceScore: 0.8,
      modelsUsed: ["prophet"],
      modelWeights: { prophet: 1 },
    };

    const actualPoints: ChartPoint[] = [
      {
        dateLabel: "2026-06-05",
        actualClose: 95,
        bodyRange: [94, 95],
        wickRange: [93, 96],
      },
    ];

    const livePoints = [
      {
        dateLabel: "2026-06-10",
        liveForecastPrice: 101,
      },
    ];

    const trail = buildForecastTrailPoints(forecast, livePoints, actualPoints, false, 1);
    expect(trail[0]?.dateLabel).toBe("2026-06-05");
    expect(trail[0]?.liveForecastPrice).toBe(95);
    expect(trail[1]?.dateLabel).toBe("2026-06-10");
  });

  it("merges overlay values into chart data by date", () => {
    const chartData = mergePoints([
      { dateLabel: "2026-06-05", actualClose: 95, bodyRange: [94, 95], wickRange: [93, 96] },
    ]);
    const overlay = [
      { dateLabel: "2026-06-05", liveForecastPrice: 95 },
      { dateLabel: "2026-06-10", liveForecastPrice: 101 },
    ];

    const merged = applyForecastOverlayToChartData(chartData, overlay);
    expect(merged.find((p) => p.dateLabel === "2026-06-05")?.liveForecastPrice).toBe(95);
    expect(merged.find((p) => p.dateLabel === "2026-06-10")).toBeUndefined();
  });
});
