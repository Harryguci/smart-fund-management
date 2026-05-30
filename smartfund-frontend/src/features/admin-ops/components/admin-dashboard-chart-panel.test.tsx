import React from "react";
import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { AdminDashboardChartPanel } from "./admin-dashboard-chart-panel";

vi.mock("next-intl", () => ({
  useTranslations: () => (key: string) =>
    ({
      chartTitle: "Portfolio Performance Timeline",
      chartSubtitle: "Weighted average of all active equity funds",
      chartRangeLabel: "Chart time range",
      range6M: "6M",
      range1Y: "1Y",
      rangeMax: "MAX",
    })[key] ?? key,
}));

vi.mock("./admin-dashboard-chart", () => ({
  DashboardChart: ({ data }: { data: { date: string }[] }) => (
    <div data-testid="dashboard-chart">
      {data.map((point) => point.date).join(",")}
    </div>
  ),
}));

describe("AdminDashboardChartPanel", () => {
  const data = [
    { date: "2025-11-01", totalAum: 1_000_000 },
    { date: "2026-01-15", totalAum: 2_000_000 },
    { date: "2026-05-30", totalAum: 3_000_000 },
  ];

  it("filters chart data when the time range changes", () => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date("2026-05-30T12:00:00Z"));

    render(
      <AdminDashboardChartPanel data={data} currency="VND" initialRange="6M" />,
    );

    expect(screen.getByTestId("dashboard-chart")).toHaveTextContent(
      "2026-01-15,2026-05-30",
    );

    fireEvent.click(screen.getByRole("button", { name: "MAX" }));

    expect(screen.getByTestId("dashboard-chart")).toHaveTextContent(
      "2025-11-01,2026-01-15,2026-05-30",
    );

    vi.useRealTimers();
  });
});
