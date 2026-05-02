import * as React from "react";
import { useTranslations } from "next-intl";
import {
  ComposedChart,
  AreaChart,
  Area,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  ResponsiveContainer,
  Cell,
  Brush,
  Line,
} from "recharts";
import {
  useStockHistory,
  useStockIntraday,
  type EodBar,
  type IntradayPoint,
} from "../../queries/use-stock-history";
import { usePriceForecast } from "../../queries/use-price-forecast";
import { Switch, Badge } from "antd";
import { RobotOutlined } from "@ant-design/icons";

interface PriceHistoryChartProps {
  symbol: string;
}

const RANGES = [
  { label: "1D", limit: 500, type: "intraday" },
  { label: "1W", limit: 5, type: "eod" },
  { label: "1M", limit: 22, type: "eod" },
  { label: "6M", limit: 130, type: "eod" },
  { label: "1Y", limit: 252, type: "eod" },
  { label: "5Y", limit: 1260, type: "eod" },
  { label: "ALL", limit: 5000, type: "eod" },
];

export function PriceHistoryChart({ symbol }: PriceHistoryChartProps) {
  const t = useTranslations("AdminMarket");
  const [selectedRange, setSelectedRange] = React.useState(RANGES[4]); // Default 1M (now index 1)
  const [zoomRange, setZoomRange] = React.useState<{
    start?: number;
    end?: number;
  }>({});
  const [showForecast, setShowForecast] = React.useState(false);

  const isIntraday = selectedRange.type === "intraday";

  const {
    data: eodData,
    isLoading: eodLoading,
    isError: eodError,
  } = useStockHistory(symbol, selectedRange.limit);

  const {
    data: intraData,
    isLoading: intraLoading,
    isError: intraError,
  } = useStockIntraday(symbol, selectedRange.limit);

  const { data: forecastData, isLoading: forecastLoading } = usePriceForecast(
    symbol,
    30,
  );

  const isLoading = isIntraday ? intraLoading : eodLoading;
  const isError = isIntraday ? intraError : eodError;
  const rawData = isIntraday ? intraData?.points : eodData?.bars;

  // Reset zoom when range (limit) changes
  React.useEffect(() => {
    setZoomRange({});
  }, [selectedRange]);

  const chartData = React.useMemo(() => {
    if (!rawData) return [];

    if (isIntraday) {
      const points = rawData as IntradayPoint[];
      if (points.length === 0) return [];

      // Sort by actual time
      const sorted = [...points].sort(
        (a, b) => new Date(a.tsUtc).getTime() - new Date(b.tsUtc).getTime(),
      );

      // Filter to only include the last session (most recent day)
      const lastPointDate = new Date(
        sorted[sorted.length - 1].tsUtc,
      ).toLocaleDateString();
      const lastSessionPoints = sorted.filter(
        (p) => new Date(p.tsUtc).toLocaleDateString() === lastPointDate,
      );

      const minTime = new Date(lastSessionPoints[0].tsUtc).getTime();
      const maxTime = new Date(
        lastSessionPoints[lastSessionPoints.length - 1].tsUtc,
      ).getTime();
      const timeSpan = maxTime - minTime;

      return lastSessionPoints.map((p, idx) => ({
        ...p,
        time: new Date(p.tsUtc).getTime() + idx, // Ensure uniqueness to avoid vertical lines
        price: p.lastPrice,
        low: p.lastPrice,
        high: p.lastPrice,
      }));
    } else {
      const sortedBars = [...(rawData as EodBar[])].sort((a, b) =>
        a.barDate.localeCompare(b.barDate),
      );

      return sortedBars.map((b) => ({
        ...b,
        dateLabel: b.barDate,
        bodyRange: [Math.min(b.open, b.close), Math.max(b.open, b.close)],
        wickRange: [b.low, b.high],
      }));
    }
  }, [rawData, isIntraday]);

  const combinedData = React.useMemo(() => {
    if (!showForecast || !forecastData || isIntraday) return chartData;

    const forecastPoints = forecastData.points.map((p) => ({
      dateLabel: p.timestamp.split("T")[0],
      close: p.predicted_price,
      predictedPrice: p.predicted_price,
      confidenceLower: p.confidence_lower,
      confidenceUpper: p.confidence_upper,
      confidenceRange: [p.confidence_lower, p.confidence_upper],
      isForecast: true,
      // For candlestick rendering (if needed, but usually we just show a line for forecast)
      bodyRange: [p.predicted_price, p.predicted_price],
      wickRange: [p.confidence_lower, p.confidence_upper],
    }));

    return [...chartData, ...forecastPoints];
  }, [chartData, forecastData, showForecast, isIntraday]);

  const timeSpan = React.useMemo(() => {
    if (!isIntraday || chartData.length < 2) return 0;
    const minTime = (chartData[0] as any).time;
    const maxTime = (chartData[chartData.length - 1] as any).time;
    return maxTime - minTime;
  }, [chartData, isIntraday]);

  const { minLow, maxHigh } = React.useMemo(() => {
    const visibleData =
      zoomRange.start !== undefined && zoomRange.end !== undefined
        ? combinedData.slice(zoomRange.start, zoomRange.end + 1)
        : combinedData;

    if (visibleData.length === 0) return { minLow: 0, maxHigh: 0 };

    const lows = visibleData.map((b: any) => b.confidenceLower ?? b.low);
    const highs = visibleData.map((b: any) => b.confidenceUpper ?? b.high);

    return {
      minLow: Math.min(...lows),
      maxHigh: Math.max(...highs),
    };
  }, [combinedData, zoomRange]);

  if (isLoading) {
    return (
      <div className="w-full h-[450px] flex items-center justify-center mg-card">
        <div className="w-8 h-8 rounded-full border-2 border-[var(--mg-accent-start)]/20 border-t-[var(--mg-accent-start)] animate-spin" />
      </div>
    );
  }

  if (isError || !rawData || rawData.length === 0) {
    return (
      <div className="w-full h-[450px] flex items-center justify-center mg-card">
        <div className="text-center space-y-2">
          <p className="text-sm text-[var(--mg-text-muted)]">
            {t("noData", { defaultValue: "No history data available" })}
          </p>
          <button
            onClick={() => setSelectedRange({ ...selectedRange })}
            className="text-xs text-[var(--mg-accent-start)] hover:underline"
          >
            Retry
          </button>
        </div>
      </div>
    );
  }

  const padding = (maxHigh - minLow) * 0.15;

  return (
    <div className="w-full h-[450px] mg-card p-4 flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <h3 className="text-sm font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
          {isIntraday
            ? t("intradayTitle", { defaultValue: "Intraday Performance" })
            : t("priceHistoryTitle", { defaultValue: "Price History" })}
        </h3>

        <div className="flex items-center gap-4">
          <div className="flex items-center gap-2 px-3 py-1 bg-[var(--mg-bg-elevated)] rounded-lg border border-[var(--mg-border)]">
            <RobotOutlined
              className={
                showForecast
                  ? "text-[var(--mg-accent-start)]"
                  : "text-[var(--mg-text-muted)]"
              }
            />
            <span className="text-[10px] font-bold text-[var(--mg-text-secondary)] uppercase">
              AI Forecast
            </span>
            <Switch
              size="small"
              checked={showForecast}
              onChange={setShowForecast}
              disabled={isIntraday || !forecastData}
            />
          </div>

          <div className="flex gap-1 p-1 bg-[var(--mg-bg-elevated)] rounded-lg border border-[var(--mg-border)]">
            {RANGES.map((r) => (
              <button
                key={r.label}
                onClick={() => setSelectedRange(r)}
                className={`px-3 py-1 text-[10px] font-bold rounded-md transition-all ${
                  selectedRange.label === r.label
                    ? "bg-[var(--mg-accent-start)] text-white shadow-lg"
                    : "text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] hover:bg-[var(--mg-bg-primary)]"
                }`}
              >
                {r.label}
              </button>
            ))}
          </div>
        </div>
      </div>

      <div className="flex-1 w-full min-h-0">
        <ResponsiveContainer width="100%" height="100%">
          {isIntraday ? (
            <AreaChart
              data={chartData}
              margin={{ top: 10, right: 10, left: 0, bottom: 0 }}
            >
              <defs>
                <linearGradient id="colorPrice" x1="0" y1="0" x2="0" y2="1">
                  <stop
                    offset="5%"
                    stopColor="var(--mg-accent-start)"
                    stopOpacity={0.3}
                  />
                  <stop
                    offset="95%"
                    stopColor="var(--mg-accent-start)"
                    stopOpacity={0}
                  />
                </linearGradient>
              </defs>
              <CartesianGrid
                strokeDasharray="3 3"
                stroke="var(--mg-border)"
                vertical={false}
              />
              <XAxis
                type="number"
                dataKey="time"
                domain={["dataMin", "dataMax"]}
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickMargin={8}
                minTickGap={50}
                tickFormatter={(v) => {
                  try {
                    const date = new Date(v);
                    return date.toLocaleTimeString([], {
                      hour: "2-digit",
                      minute: "2-digit",
                      second: "2-digit",
                      ...(timeSpan < 60000
                        ? { fractionalSecondDigits: 3 }
                        : {}),
                    });
                  } catch {
                    return v;
                  }
                }}
              />
              <YAxis
                domain={[minLow - padding, maxHigh + padding]}
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickFormatter={(v) => v.toLocaleString()}
                orientation="right"
                tickMargin={8}
              />
              <Tooltip
                labelFormatter={(v) => {
                  try {
                    return new Date(v).toLocaleString([], {
                      hour: "2-digit",
                      minute: "2-digit",
                      second: "2-digit",
                      ...(timeSpan < 60000
                        ? { fractionalSecondDigits: 3 }
                        : {}),
                    });
                  } catch {
                    return v;
                  }
                }}
                contentStyle={{
                  backgroundColor: "var(--mg-bg-elevated)",
                  borderColor: "var(--mg-border-strong)",
                  color: "var(--mg-text-primary)",
                  fontSize: "12px",
                  borderRadius: "8px",
                }}
              />
              <Area
                type="linear"
                dataKey="price"
                stroke="var(--mg-accent-start)"
                fillOpacity={1}
                fill="url(#colorPrice)"
                strokeWidth={2}
                isAnimationActive={false}
                connectNulls
              />
            </AreaChart>
          ) : (
            <ComposedChart
              data={combinedData}
              margin={{ top: 10, right: 10, left: 0, bottom: 0 }}
            >
              <defs>
                <linearGradient
                  id="forecastGradient"
                  x1="0"
                  y1="0"
                  x2="0"
                  y2="1"
                >
                  <stop
                    offset="5%"
                    stopColor="var(--mg-info)"
                    stopOpacity={0.15}
                  />
                  <stop
                    offset="95%"
                    stopColor="var(--mg-info)"
                    stopOpacity={0.01}
                  />
                </linearGradient>
              </defs>
              <CartesianGrid
                strokeDasharray="3 3"
                stroke="var(--mg-border)"
                vertical={false}
              />
              <XAxis xAxisId="wick" dataKey="dateLabel" hide />
              <XAxis
                xAxisId="body"
                dataKey="dateLabel"
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickMargin={8}
                tickFormatter={(v) => {
                  const parts = v.split("-");
                  return selectedRange.limit > 300
                    ? parts[0]
                    : `${parts[1]}/${parts[2]}`;
                }}
              />
              <YAxis
                domain={[minLow - padding, maxHigh + padding]}
                stroke="var(--mg-text-muted)"
                fontSize={10}
                tickFormatter={(v) => v.toLocaleString()}
                orientation="right"
                tickMargin={8}
              />
              <Tooltip
                contentStyle={{
                  backgroundColor: "var(--mg-bg-elevated)",
                  borderColor: "var(--mg-border-strong)",
                  color: "var(--mg-text-primary)",
                  fontSize: "12px",
                  borderRadius: "8px",
                  boxShadow: "0 10px 15px -3px rgba(0, 0, 0, 0.1)",
                }}
                itemStyle={{ color: "var(--mg-text-primary)" }}
                labelStyle={{
                  color: "var(--mg-text-secondary)",
                  marginBottom: "4px",
                }}
                formatter={(value: any, name: string, props: any) => {
                  const payload = props.payload;
                  if (payload.isForecast) {
                    // Only show tooltip content once (for the predictedPrice line/area)
                    if (name !== "predictedPrice") return [null, null];

                    return [
                      <div key="forecast" className="space-y-1">
                        <div className="flex justify-between gap-4">
                          <span className="text-[var(--mg-accent-start)] font-bold">
                            AI Prediction:
                          </span>
                          <span className="font-bold">
                            {payload.predictedPrice?.toLocaleString()}
                          </span>
                        </div>
                        <div className="flex justify-between gap-4 border-t border-[var(--mg-border)] pt-1 mt-1">
                          <span className="text-[var(--mg-text-muted)]">
                            Confidence Upper:
                          </span>
                          <span>
                            {payload.confidenceUpper?.toLocaleString()}
                          </span>
                        </div>
                        <div className="flex justify-between gap-4">
                          <span className="text-[var(--mg-text-muted)]">
                            Confidence Lower:
                          </span>
                          <span>
                            {payload.confidenceLower?.toLocaleString()}
                          </span>
                        </div>
                      </div>,
                      "",
                    ];
                  }

                  if (name === "bodyRange") {
                    const { open, high, low, close, volume } = payload;
                    return [
                      <div key="ohlc" className="space-y-1">
                        <div className="flex justify-between gap-4">
                          <span className="text-[var(--mg-text-muted)]">
                            Price:
                          </span>
                          <span className="font-bold">
                            {close?.toLocaleString()}
                          </span>
                        </div>
                        <div className="flex justify-between gap-4">
                          <span className="text-[var(--mg-text-muted)]">
                            Top (H):
                          </span>
                          <span>{high?.toLocaleString()}</span>
                        </div>
                        <div className="flex justify-between gap-4">
                          <span className="text-[var(--mg-text-muted)]">
                            Bottom (L):
                          </span>
                          <span>{low?.toLocaleString()}</span>
                        </div>
                        <div className="flex justify-between gap-4 border-t border-[var(--mg-border)] pt-1 mt-1">
                          <span className="text-[var(--mg-text-muted)]">
                            Volume:
                          </span>
                          <span>{volume?.toLocaleString() || "0"}</span>
                        </div>
                      </div>,
                      "",
                    ];
                  }
                  return [null, null]; // Hide other entries (wickRange, confidenceUpper)
                }}
              />

              {showForecast && (
                <Area
                  xAxisId="body"
                  type="monotone"
                  dataKey="confidenceUpper"
                  baseValue="confidenceLower"
                  stroke="none"
                  fill="url(#forecastGradient)"
                  connectNulls
                  isAnimationActive={false}
                />
              )}

              {showForecast && (
                <Line
                  xAxisId="body"
                  type="monotone"
                  dataKey="predictedPrice"
                  stroke="var(--mg-info)"
                  strokeWidth={2}
                  strokeDasharray="5 5"
                  dot={false}
                  connectNulls
                  isAnimationActive={false}
                />
              )}

              <Bar
                xAxisId="wick"
                dataKey="wickRange"
                barSize={1}
                isAnimationActive={false}
              >
                {chartData.map((entry, index) => (
                  <Cell
                    key={`wick-${index}`}
                    fill={
                      (entry as any).close >= (entry as any).open
                        ? "#10b981"
                        : "#ef4444"
                    }
                  />
                ))}
              </Bar>

              <Bar
                xAxisId="body"
                dataKey="bodyRange"
                barSize={selectedRange.limit > 500 ? 2 : 8}
                isAnimationActive={false}
              >
                {chartData.map((entry, index) => (
                  <Cell
                    key={`body-${index}`}
                    fill={
                      (entry as any).close >= (entry as any).open
                        ? "#10b981"
                        : "#ef4444"
                    }
                  />
                ))}
              </Bar>

              <Brush
                dataKey="dateLabel"
                height={30}
                stroke="var(--mg-accent-start)"
                fill="var(--mg-bg-elevated)"
                tickFormatter={() => ""}
                startIndex={zoomRange.start}
                endIndex={zoomRange.end}
                onChange={(obj: any) =>
                  setZoomRange({ start: obj.startIndex, end: obj.endIndex })
                }
              />
            </ComposedChart>
          )}
        </ResponsiveContainer>
      </div>
    </div>
  );
}
