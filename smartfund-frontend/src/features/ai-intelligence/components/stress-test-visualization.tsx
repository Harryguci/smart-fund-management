"use client";

import { useMemo } from "react";
import {
  ResponsiveContainer,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
  Cell,
} from "recharts";
import type {
  StressTestResponse,
  StressTestScenarioResult,
} from "@/lib/api/price-forecasting";

type Props = {
  data: StressTestResponse;
  height?: number;
};

type ScenarioChartData = {
  name: string;
  loss: number;
  var95: number;
  worstCase: number;
};

export function StressTestVisualization({ data, height = 300 }: Props) {
  const chartData = useMemo<ScenarioChartData[]>(() => {
    return data.scenarios.map((scenario) => ({
      name: scenario.scenarioName,
      loss: Math.abs(scenario.lossPercent),
      var95: Math.abs(scenario.var95 ?? 0),
      worstCase: Math.abs(scenario.worstCaseLoss ?? 0),
    }));
  }, [data.scenarios]);

  const formatPercent = (value: number) => {
    return `${value.toFixed(1)}%`;
  };

  const CustomTooltip = ({
    active,
    payload,
    label,
  }: {
    active?: boolean;
    payload?: Array<{ color: string; dataKey: string; value: number }>;
    label?: string;
  }) => {
    if (active && payload && payload.length) {
      return (
        <div className="bg-[#0A0E14] border border-[var(--mg-border)] p-3 rounded-lg shadow-xl">
          <p className="text-[10px] text-[var(--mg-text-muted)] mb-2">
            {label}
          </p>
          {payload?.map((entry, index) => (
            <p key={index} className="text-xs mb-1">
              <span
                className="inline-block w-2 h-2 rounded-full mr-2"
                style={{ backgroundColor: entry.color }}
              />
              {entry.dataKey === "loss" && "Portfolio Loss: "}
              {entry.dataKey === "var95" && "VaR 95%: "}
              {entry.dataKey === "worstCase" && "Worst Case: "}
              <span className="font-semibold text-[var(--mg-text-primary)]">
                {formatPercent(entry.value)}
              </span>
            </p>
          ))}
        </div>
      );
    }
    return null;
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">
            Stress Test Results
          </h3>
          <p className="text-xs text-[var(--mg-text-muted)]">
            Portfolio Value: ${data.currentPortfolioValue.toLocaleString()}
          </p>
        </div>
        <div className="text-right">
          <div className="text-xs text-[var(--mg-text-muted)]">Total Risk</div>
          <div className="text-sm font-semibold text-rose-400">
            {formatPercent(data.totalRiskExposure)}
          </div>
        </div>
      </div>

      <div className="h-[300px]">
        <ResponsiveContainer width="100%" height="100%">
          <BarChart
            data={chartData}
            margin={{ top: 10, right: 30, left: 10, bottom: 0 }}
          >
            <CartesianGrid
              strokeDasharray="3 3"
              stroke="rgba(255,255,255,0.05)"
            />
            <XAxis
              dataKey="name"
              tick={{ fill: "var(--mg-text-muted)", fontSize: 11 }}
              axisLine={{ stroke: "rgba(255,255,255,0.1)" }}
              tickLine={{ stroke: "rgba(255,255,255,0.1)" }}
            />
            <YAxis
              tickFormatter={formatPercent}
              tick={{ fill: "var(--mg-text-muted)", fontSize: 11 }}
              axisLine={{ stroke: "rgba(255,255,255,0.1)" }}
              tickLine={{ stroke: "rgba(255,255,255,0.1)" }}
            />
            <Tooltip content={<CustomTooltip />} />
            <Legend />
            <Bar dataKey="loss" fill="#F43F5E" name="Portfolio Loss" />
            <Bar dataKey="var95" fill="#F59E0B" name="VaR 95%" opacity={0.8} />
            <Bar
              dataKey="worstCase"
              fill="#10B981"
              name="Worst Case"
              opacity={0.6}
            />
          </BarChart>
        </ResponsiveContainer>
      </div>

      <div className="grid grid-cols-2 gap-4">
        {data.scenarios.map((scenario, idx) => (
          <div key={idx} className="bg-[var(--mg-bg-subtle)] p-3 rounded-lg">
            <div className="flex items-center justify-between mb-2">
              <h4 className="text-sm font-semibold text-[var(--mg-text-primary)]">
                {scenario.scenarioName}
              </h4>
              <span className="text-xs text-rose-400 font-semibold">
                {formatPercent(Math.abs(scenario.lossPercent))}
              </span>
            </div>
            <div className="grid grid-cols-2 gap-2 text-xs text-[var(--mg-text-secondary)]">
              <div>
                Before: ${scenario.portfolioValueBefore.toLocaleString()}
              </div>
              <div>After: ${scenario.portfolioValueAfter.toLocaleString()}</div>
              <div>VaR 95%: {formatPercent(Math.abs(scenario.var95 ?? 0))}</div>
              <div>
                Worst: {formatPercent(Math.abs(scenario.worstCaseLoss ?? 0))}
              </div>
            </div>
          </div>
        ))}
      </div>

      {data.recommendations.length > 0 && (
        <div>
          <h4 className="text-xs font-semibold text-[var(--mg-text-muted)] uppercase tracking-wider mb-2">
            Risk Mitigation
          </h4>
          <ul className="space-y-1">
            {data.recommendations.map((rec, idx) => (
              <li
                key={idx}
                className="text-xs text-[var(--mg-text-secondary)] flex items-start"
              >
                <span className="w-1 h-1 bg-emerald-400 rounded-full mt-2 mr-2 flex-shrink-0" />
                {rec}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}

// Compact version for cards
export function CompactStressTest({ data }: { data: StressTestResponse }) {
  const worstScenario = useMemo(() => {
    return data.scenarios.reduce((prev, current) => {
      return Math.abs(current.lossPercent) > Math.abs(prev.lossPercent)
        ? current
        : prev;
    });
  }, [data.scenarios]);

  const formatPercent = (value: number) => {
    return `${value.toFixed(1)}%`;
  };

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between">
        <span className="text-xs text-[var(--mg-text-muted)]">
          Worst Case Loss
        </span>
        <span className="text-sm font-semibold text-rose-400">
          {formatPercent(Math.abs(worstScenario.lossPercent))}
        </span>
      </div>
      <div className="flex items-center justify-between">
        <span className="text-xs text-[var(--mg-text-muted)]">
          Total Risk Exposure
        </span>
        <span className="text-sm font-semibold text-rose-400">
          {formatPercent(data.totalRiskExposure)}
        </span>
      </div>
      <div className="text-xs text-[var(--mg-text-muted)]">
        Scenario: {worstScenario.scenarioName}
      </div>
    </div>
  );
}
