import * as React from "react";
import { useTranslations } from "next-intl";
import {
  ComposedChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  Cell,
} from "recharts";
import { useStockHistory, type EodBar } from "../../queries/use-stock-history";

// Candlestick rendering logic is now handled via native Bar components and Cells
// to avoid scaling issues with custom SVG shapes.

interface PriceHistoryChartProps {
  symbol: string;
}

export function PriceHistoryChart({ symbol }: PriceHistoryChartProps) {
  const t = useTranslations("AdminMarket");
  const { data, isLoading, isError } = useStockHistory(symbol);

  if (isLoading) {
    return (
      <div className="w-full h-[400px] flex items-center justify-center mg-card">
        <div className="w-8 h-8 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
      </div>
    );
  }

  if (isError || !data || data.bars.length === 0) {
    return (
      <div className="w-full h-[400px] flex items-center justify-center mg-card">
        <p className="text-sm text-[var(--mg-text-muted)]">{t("noData", { defaultValue: "No history data available" })}</p>
      </div>
    );
  }

  // Map data so Recharts can stack or use range for the bar.
  // For a custom shape, we just need the raw values in the payload and map them.
  // The 'dataKey' for the bar can be an array [min(open,close), max(open,close)] to let Recharts calculate y and height.
  const chartData = data.bars.map((b) => ({
    ...b,
    dateLabel: b.barDate,
    bodyRange: [Math.min(b.open, b.close), Math.max(b.open, b.close)],
    wickRange: [b.low, b.high],
  }));

  const minLow = Math.min(...data.bars.map((b) => b.low));
  const maxHigh = Math.max(...data.bars.map((b) => b.high));
  const padding = (maxHigh - minLow) * 0.1;

  return (
    <div className="w-full h-[400px] mg-card p-4 flex flex-col gap-4">
      <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
        {t("priceHistoryTitle", { defaultValue: "Price History" })}
      </h3>
      <div className="flex-1 w-full min-h-0">
        <ResponsiveContainer width="100%" height="100%">
          <ComposedChart data={chartData} margin={{ top: 10, right: 10, left: 0, bottom: 0 }}>
            <CartesianGrid strokeDasharray="3 3" stroke="var(--mg-border)" vertical={false} />
            <XAxis 
              dataKey="dateLabel" 
              stroke="var(--mg-text-muted)" 
              fontSize={10} 
              tickMargin={8} 
              tickFormatter={(v) => v.split("-").slice(1).join("/")} 
            />
            <YAxis 
              domain={[minLow - padding, maxHigh + padding]} 
              stroke="var(--mg-text-muted)" 
              fontSize={10} 
              tickFormatter={(v) => v.toFixed(2)} 
              orientation="right"
              tickMargin={8}
            />
            <Tooltip
              contentStyle={{
                backgroundColor: "var(--mg-bg-elevated)",
                borderColor: "var(--mg-border-strong)",
                color: "var(--mg-text-primary)",
                fontSize: "12px",
              }}
              itemStyle={{ color: "var(--mg-text-primary)" }}
              labelStyle={{ color: "var(--mg-text-secondary)", marginBottom: "4px" }}
              formatter={(value: any, name: string, props: any) => {
                if (name === "bodyRange") {
                  const { open, high, low, close } = props.payload;
                  return [
                    `O: ${open.toFixed(2)} H: ${high.toFixed(2)} L: ${low.toFixed(2)} C: ${close.toFixed(2)}`,
                    "OHLC"
                  ];
                }
                return [value, name];
              }}
            />
            {/* Wick Bar (Thin) */}
            <Bar 
              dataKey="wickRange" 
              barSize={2}
              isAnimationActive={false}
              xAxisId={0}
              yAxisId={0}
            >
              {chartData.map((entry, index) => (
                <Cell 
                  key={`wick-${index}`} 
                  fill={entry.close >= entry.open ? "#10b981" : "#ef4444"} 
                />
              ))}
            </Bar>
            {/* Body Bar (Wide) */}
            <Bar 
              dataKey="bodyRange" 
              barSize={12}
              isAnimationActive={false}
              xAxisId={0}
              yAxisId={0}
            >
              {chartData.map((entry, index) => (
                <Cell 
                  key={`body-${index}`} 
                  fill={entry.close >= entry.open ? "#10b981" : "#ef4444"} 
                />
              ))}
            </Bar>
          </ComposedChart>
        </ResponsiveContainer>
      </div>
    </div>
  );
}
