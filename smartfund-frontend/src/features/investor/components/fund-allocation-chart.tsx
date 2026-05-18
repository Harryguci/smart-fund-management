"use client";

import { PieChart, Pie, Cell, Tooltip, ResponsiveContainer } from "recharts";
import { useTranslations } from "next-intl";
import { useInvestorCertificatePositionsAllFunds } from "@/features/investor/queries/use-investor-balances";
import { resolveFundCode, resolveFundName } from "@/features/investor/utils/fund-name";

const SLICE_COLORS = ["#93afd6", "#96dea1", "#f4be6d", "#ff8b88", "#90c8ff", "#a78bfa"];

interface TooltipPayload {
  name: string;
  value: number;
  payload: { pct: number; code: string };
}

function CustomTooltip({ active, payload }: { active?: boolean; payload?: TooltipPayload[] }) {
  if (!active || !payload?.length) return null;
  const item = payload[0];
  return (
    <div
      className="text-xs px-3 py-2 rounded-xl"
      style={{
        background: "var(--mg-surface)",
        border: "1px solid var(--mg-border)",
        color: "var(--mg-text-primary)",
      }}
    >
      <p className="font-semibold">{item.name}</p>
      <p className="text-[var(--mg-text-secondary)] mt-0.5">
        {item.value.toLocaleString(undefined, { maximumFractionDigits: 4 })} units
      </p>
      <p className="text-[var(--mg-text-secondary)]">{item.payload.pct.toFixed(2)}%</p>
    </div>
  );
}

export function FundAllocationChart() {
  const t = useTranslations("Dashboard");
  const { data: positions, isLoading, error } = useInvestorCertificatePositionsAllFunds();

  const activePositions = (positions ?? []).filter((p) => p.unitsBalance > 0);
  const totalUnits = activePositions.reduce((s, p) => s + p.unitsBalance, 0);

  const chartData = activePositions.map((p) => ({
    name: resolveFundName(p.fundId),
    code: resolveFundCode(p.fundId),
    value: p.unitsBalance,
    pct: totalUnits > 0 ? (p.unitsBalance / totalUnits) * 100 : 0,
  }));

  return (
    <div className="mg-card p-5 h-full flex flex-col gap-4">
      <div>
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)]">{t("allocationChart.title")}</h3>
        <p className="text-xs text-[var(--mg-text-muted)] mt-0.5">{t("allocationChart.subtitle")}</p>
      </div>

      {isLoading && (
        <div className="flex-1 flex items-center justify-center">
          <div className="w-36 h-36 rounded-full bg-[var(--mg-border)] animate-pulse" />
        </div>
      )}

      {error && (
        <p className="text-xs text-[var(--mg-danger)]">{t("allocationChart.error")}</p>
      )}

      {!isLoading && !error && activePositions.length === 0 && (
        <div className="flex-1 flex flex-col items-center justify-center gap-2 text-center">
          <div
            className="w-32 h-32 rounded-full border-4 border-dashed flex items-center justify-center"
            style={{ borderColor: "var(--mg-border-strong)" }}
          >
            <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="var(--mg-text-muted)" strokeWidth="1.5">
              <circle cx="12" cy="12" r="10" /><path d="M12 8v4l3 3" />
            </svg>
          </div>
          <p className="text-xs text-[var(--mg-text-muted)]">{t("allocationChart.noPositions")}</p>
          <p className="text-[10px] text-[var(--mg-text-muted)]">{t("allocationChart.noPositionsHint")}</p>
        </div>
      )}

      {!isLoading && !error && activePositions.length > 0 && (
        <div className="flex-1 flex flex-col gap-4">
          <div className="relative" style={{ height: 220 }}>
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie
                  data={chartData}
                  cx="50%"
                  cy="50%"
                  innerRadius={62}
                  outerRadius={90}
                  paddingAngle={3}
                  dataKey="value"
                  strokeWidth={0}
                >
                  {chartData.map((_, idx) => (
                    <Cell key={idx} fill={SLICE_COLORS[idx % SLICE_COLORS.length]} />
                  ))}
                </Pie>
                <Tooltip content={<CustomTooltip />} />
              </PieChart>
            </ResponsiveContainer>
            <div className="absolute inset-0 flex flex-col items-center justify-center pointer-events-none">
              <span className="text-[10px] text-[var(--mg-text-muted)] uppercase tracking-wider">{t("allocationChart.totalUnits")}</span>
              <span className="text-lg font-bold mg-data text-[var(--mg-text-primary)]">
                {totalUnits.toLocaleString(undefined, { maximumFractionDigits: 2 })}
              </span>
              <span className="text-[10px] text-[var(--mg-text-muted)]">{t("kpi.totalUnits")}</span>
            </div>
          </div>

          <div className="flex flex-col gap-2">
            {chartData.map((item, idx) => (
              <div key={item.code} className="flex items-center gap-2">
                <div
                  className="w-2 h-2 rounded-full shrink-0"
                  style={{ background: SLICE_COLORS[idx % SLICE_COLORS.length] }}
                />
                <span className="text-xs text-[var(--mg-text-secondary)] truncate flex-1">{item.name}</span>
                <span className="text-xs mg-data text-[var(--mg-text-muted)] shrink-0">
                  {item.value.toLocaleString(undefined, { maximumFractionDigits: 2 })}
                </span>
                <span className="text-xs mg-data font-semibold shrink-0" style={{ color: SLICE_COLORS[idx % SLICE_COLORS.length] }}>
                  {item.pct.toFixed(1)}%
                </span>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
