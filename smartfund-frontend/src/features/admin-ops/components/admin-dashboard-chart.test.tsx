import React from "react";
import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { DashboardChart } from "./admin-dashboard-chart";

vi.mock("next-intl", () => ({
  useTranslations: () => (key: string) =>
    ({
      chartEmptyTitle: "No performance data yet",
      chartEmptyDescription: "Historical NAV data is not available yet.",
      chartErrorTitle: "Performance data unavailable",
      chartErrorDescription: "The dashboard could not load chart data.",
      kpiTotalAum: "Total AUM",
    })[key] ?? key,
}));

vi.mock("recharts", () => ({
  ResponsiveContainer: ({ children }: { children?: React.ReactNode }) => (
    <div data-testid="responsive-container">{children}</div>
  ),
  AreaChart: ({ children }: { children?: React.ReactNode }) => <div>{children}</div>,
  Area: () => null,
  XAxis: () => null,
  YAxis: () => null,
  CartesianGrid: () => null,
  Tooltip: () => null,
}));

describe("DashboardChart", () => {
  it("shows an error state when the chart request fails", () => {
    render(<DashboardChart data={[]} errorMessage="gateway timeout" />);

    expect(screen.getByText("Performance data unavailable")).toBeInTheDocument();
    expect(screen.getByText("The dashboard could not load chart data.")).toBeInTheDocument();
    expect(screen.getByText("gateway timeout")).toBeInTheDocument();
  });

  it("shows the empty state when there is no data and no error", () => {
    render(<DashboardChart data={[]} />);

    expect(screen.getByText("No performance data yet")).toBeInTheDocument();
    expect(screen.getByText("Historical NAV data is not available yet.")).toBeInTheDocument();
  });
});
