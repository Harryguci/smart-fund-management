"use client";

import { useState, useEffect, useMemo } from "react";
import {
  usePriceForecast,
  useFairValueAnalysis,
  useRecommendations,
  useStressTest,
} from "../queries/use-price-forecast";
import {
  PriceForecastChart,
  MiniForecastSparkline,
} from "../components/price-forecast-chart";
import {
  FairValueAnalysis,
  CompactFairValue,
} from "../components/fair-value-analysis";
import {
  RecommendationsPanel,
  BatchRecommendations,
} from "../components/recommendations-panel";
import {
  StressTestVisualization,
  CompactStressTest,
} from "../components/stress-test-visualization";
import { useMarketQuotesBatch } from "@/features/market-data/queries/use-market-quotes-batch";

type Props = {
  symbol?: string;
};

export function ForestDashboard({ symbol = "AAPL" }: Props) {
  const [selectedSymbol, setSelectedSymbol] = useState(symbol);
  const [forecastHorizon, setForecastHorizon] = useState(30);
  const [activeTab, setActiveTab] = useState<
    "forecast" | "valuation" | "recommendations" | "stress-test"
  >("forecast");

  // Market data for current price
  const quotesQuery = useMarketQuotesBatch({
    symbols: [selectedSymbol],
    refetchIntervalMs: 8_000,
  });

  const currentPrice = quotesQuery.data?.[0]?.lastPrice;

  // AI Intelligence queries
  const forecastQuery = usePriceForecast({
    symbol: selectedSymbol,
    horizon: forecastHorizon,
    includeTechnicals: true,
    includeSentiment: true,
    useEnsemble: true,
  });

  const fairValueQuery = useFairValueAnalysis({
    symbol: selectedSymbol,
    method: "ensemble",
    includeSentimentAdjustment: true,
  });

  const recommendationsQuery = useRecommendations(selectedSymbol);

  const stressTestMutation = useStressTest();

  // Mock portfolio for stress testing
  const mockPortfolio = useMemo(
    () => ({
      portfolioHoldings: [
        { symbol: selectedSymbol, quantity: 100, avgCost: currentPrice || 100 },
        { symbol: "IVV", quantity: 50, avgCost: 400 },
        { symbol: "BTC", quantity: 0.5, avgCost: 50000 },
      ],
      scenarios: [
        { name: "Market Crash", marketShock: -0.3 },
        {
          name: "Tech Correction",
          marketShock: -0.2,
          sectorShocks: { tech: -0.4 },
        },
        { name: "Bull Run", marketShock: 0.25 },
      ],
    }),
    [currentPrice, selectedSymbol],
  );

  useEffect(() => {
    if (selectedSymbol && currentPrice) {
      // Trigger stress test when symbol changes
      stressTestMutation.mutate(mockPortfolio);
    }
  }, [mockPortfolio, selectedSymbol, currentPrice, stressTestMutation]);

  const handleSymbolChange = (newSymbol: string) => {
    setSelectedSymbol(newSymbol.toUpperCase());
  };

  const handleForecastUpdate = () => {
    // Trigger new forecast
    forecastQuery.refetch();
  };

  const tabs = [
    { key: "forecast", label: "Price Forecast", icon: "📈" },
    { key: "valuation", label: "Fair Value", icon: "💰" },
    { key: "recommendations", label: "AI Recommendations", icon: "🤖" },
    { key: "stress-test", label: "Risk Analysis", icon: "⚠️" },
  ];

  return (
    <div className="min-h-screen bg-[#0A0E14] text-[var(--mg-text-primary)]">
      {/* Header */}
      <div className="border-b border-[var(--mg-border)]">
        <div className="max-w-7xl mx-auto px-6 py-4">
          <div className="flex items-center justify-between">
            <div>
              <h1 className="text-2xl font-bold bg-gradient-to-r from-emerald-400 to-blue-400 bg-clip-text text-transparent">
                🌲 Forest AI Intelligence
              </h1>
              <p className="text-sm text-[var(--mg-text-muted)]">
                Advanced Price Forecasting & Investment Analysis
              </p>
            </div>
            <div className="flex items-center gap-4">
              <div className="text-right">
                <div className="text-xs text-[var(--mg-text-muted)]">
                  Current Price
                </div>
                <div className="text-lg font-semibold">
                  $
                  {currentPrice?.toLocaleString(undefined, {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2,
                  }) || "—"}
                </div>
              </div>
              <div className="flex gap-2">
                {["AAPL", "IVV", "BTC", "SPY"].map((sym) => (
                  <button
                    key={sym}
                    onClick={() => handleSymbolChange(sym)}
                    className={`px-3 py-1 rounded-full text-sm font-medium transition-colors ${
                      selectedSymbol === sym
                        ? "bg-emerald-500/20 text-emerald-300 border border-emerald-500/30"
                        : "bg-white/[0.02] text-[var(--mg-text-muted)] hover:bg-white/[0.05] border border-white/5"
                    }`}
                  >
                    {sym}
                  </button>
                ))}
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Navigation */}
      <div className="border-b border-[var(--mg-border)]">
        <div className="max-w-7xl mx-auto px-6">
          <div className="flex space-x-8">
            {tabs.map((tab) => (
              <button
                key={tab.key}
                onClick={() =>
                  setActiveTab(
                    tab.key as
                      | "forecast"
                      | "valuation"
                      | "recommendations"
                      | "stress-test",
                  )
                }
                className={`flex items-center gap-2 py-4 px-2 border-b-2 font-medium text-sm transition-colors ${
                  activeTab === tab.key
                    ? "border-emerald-400 text-emerald-400"
                    : "border-transparent text-[var(--mg-text-muted)] hover:text-[var(--mg-text-primary)] hover:border-white/30"
                }`}
              >
                <span>{tab.icon}</span>
                {tab.label}
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* Main Content */}
      <div className="max-w-7xl mx-auto px-6 py-6">
        {activeTab === "forecast" && (
          <div className="space-y-6">
            {/* Forecast Controls */}
            <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
              <div className="flex items-center justify-between mb-4">
                <h2 className="text-lg font-semibold">Price Forecast</h2>
                <div className="flex items-center gap-4">
                  <select
                    value={forecastHorizon}
                    onChange={(e) =>
                      setForecastHorizon(parseInt(e.target.value))
                    }
                    className="bg-white/[0.05] border border-[var(--mg-border)] rounded px-3 py-2 text-sm text-[var(--mg-text-primary)]"
                  >
                    <option value={7}>7 days</option>
                    <option value={14}>14 days</option>
                    <option value={30}>30 days</option>
                    <option value={60}>60 days</option>
                    <option value={90}>90 days</option>
                  </select>
                  <button
                    onClick={handleForecastUpdate}
                    disabled={forecastQuery.isFetching}
                    className="bg-emerald-500/20 text-emerald-300 border border-emerald-500/30 px-4 py-2 rounded-lg text-sm font-medium hover:bg-emerald-500/30 transition-colors disabled:opacity-50"
                  >
                    {forecastQuery.isFetching
                      ? "Updating..."
                      : "Refresh Forecast"}
                  </button>
                </div>
              </div>

              {/* Model Status */}
              <div className="flex items-center gap-6 text-sm text-[var(--mg-text-muted)]">
                <span>Models: Ensemble (LSTM + Transformer + vLLM)</span>
                <span>•</span>
                <span>
                  Confidence:{" "}
                  {forecastQuery.data?.confidenceScore
                    ? `${Math.round(forecastQuery.data.confidenceScore * 100)}%`
                    : "—"}
                </span>
                <span>•</span>
                <span>
                  Generated:{" "}
                  {forecastQuery.data?.generatedAt
                    ? new Date(forecastQuery.data.generatedAt).toLocaleString()
                    : "—"}
                </span>
              </div>
            </div>

            {/* Forecast Chart */}
            <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
              <div className="lg:col-span-2 bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                <h3 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-4">
                  Price Prediction Chart
                </h3>
                {forecastQuery.data ? (
                  <div className="space-y-3">
                    {forecastQuery.data.chart_path &&
                    /^(https?:)?\/\//i.test(forecastQuery.data.chart_path) ? (
                      <>
                        {/* eslint-disable-next-line @next/next/no-img-element */}
                        <img
                          src={forecastQuery.data.chart_path}
                          alt={`${selectedSymbol} forecast chart`}
                          className="w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)]"
                        />
                        <div className="text-[10px] text-[var(--mg-text-muted)]">
                          Backend chart image available. Rendered forecast chart
                          remains below for responsive viewing.
                        </div>
                      </>
                    ) : null}
                    <PriceForecastChart data={forecastQuery.data} height={400} />
                  </div>
                ) : (
                  <div className="h-96 bg-white/[0.05] rounded flex items-center justify-center">
                    <p className="text-[var(--mg-text-muted)]">
                      Loading forecast...
                    </p>
                  </div>
                )}
              </div>

              <div className="space-y-4">
                {/* Current Price Card */}
                <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                  <h4 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-2">
                    Current Analysis
                  </h4>
                  <div className="space-y-2">
                    <div className="flex justify-between">
                      <span className="text-xs text-[var(--mg-text-muted)]">
                        Symbol
                      </span>
                      <span className="text-sm font-semibold">
                        {selectedSymbol}
                      </span>
                    </div>
                    <div className="flex justify-between">
                      <span className="text-xs text-[var(--mg-text-muted)]">
                        Current Price
                      </span>
                      <span className="text-sm font-semibold">
                        ${currentPrice?.toFixed(2) || "—"}
                      </span>
                    </div>
                    <div className="flex justify-between">
                      <span className="text-xs text-[var(--mg-text-muted)]">
                        Forecast Horizon
                      </span>
                      <span className="text-sm font-semibold">
                        {forecastHorizon} days
                      </span>
                    </div>
                    <div className="flex justify-between">
                      <span className="text-xs text-[var(--mg-text-muted)]">
                        Models Used
                      </span>
                      <span className="text-xs">
                        {forecastQuery.data?.modelsUsed.join(", ") || "—"}
                      </span>
                    </div>
                  </div>
                </div>

                {/* Mini Forecast */}
                {forecastQuery.data && (
                  <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                    <h4 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-2">
                      30-Day Outlook
                    </h4>
                    <div className="flex items-center justify-between">
                      <MiniForecastSparkline data={forecastQuery.data} />
                      <div className="text-right">
                        <div className="text-xs text-[var(--mg-text-muted)]">
                          Target
                        </div>
                        <div className="text-sm font-semibold">
                          $
                          {forecastQuery.data.predictions[
                            forecastQuery.data.predictions.length - 1
                          ]?.predictedPrice.toFixed(2) || "—"}
                        </div>
                      </div>
                    </div>
                  </div>
                )}
              </div>
            </div>
          </div>
        )}

        {activeTab === "valuation" && (
          <div className="space-y-6">
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
              <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-6">
                <h2 className="text-lg font-semibold mb-4">
                  Fair Value Analysis
                </h2>
                {fairValueQuery.data ? (
                  <FairValueAnalysis data={fairValueQuery.data} />
                ) : (
                  <div className="h-64 bg-white/[0.05] rounded flex items-center justify-center">
                    <p className="text-[var(--mg-text-muted)]">
                      Loading fair value analysis...
                    </p>
                  </div>
                )}
              </div>

              <div className="space-y-4">
                <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                  <h3 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-2">
                    Quick Valuation
                  </h3>
                  {fairValueQuery.data ? (
                    <CompactFairValue data={fairValueQuery.data} />
                  ) : (
                    <p className="text-[var(--mg-text-muted)]">Loading...</p>
                  )}
                </div>

                <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                  <h3 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-2">
                    Methodology
                  </h3>
                  <div className="space-y-2 text-xs text-[var(--mg-text-muted)]">
                    <div>• DCF (Discounted Cash Flow) Analysis</div>
                    <div>• P/E Ratio Comparison</div>
                    <div>• P/B Ratio Analysis</div>
                    <div>• Sentiment-Adjusted Valuation</div>
                    <div>• Ensemble Weighting</div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        )}

        {activeTab === "recommendations" && (
          <div className="space-y-6">
            <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
              <div className="lg:col-span-2 bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-6">
                <h2 className="text-lg font-semibold mb-4">
                  AI Recommendations
                </h2>
                {recommendationsQuery.data ? (
                  <RecommendationsPanel data={recommendationsQuery.data} />
                ) : (
                  <div className="h-96 bg-white/[0.05] rounded flex items-center justify-center">
                    <p className="text-[var(--mg-text-muted)]">
                      Loading recommendations...
                    </p>
                  </div>
                )}
              </div>

              <div className="space-y-4">
                <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                  <h3 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-2">
                    Market Overview
                  </h3>
                  <BatchRecommendations data={[]} />
                </div>
              </div>
            </div>
          </div>
        )}

        {activeTab === "stress-test" && (
          <div className="space-y-6">
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
              <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-6">
                <h2 className="text-lg font-semibold mb-4">
                  Portfolio Stress Testing
                </h2>
                <StressTestVisualization
                  data={
                    stressTestMutation.data || {
                      scenarios: [],
                      currentPortfolioValue: currentPrice || 10000,
                      totalRiskExposure: 0,
                      recommendations: [],
                      generatedAt: new Date().toISOString(),
                    }
                  }
                />
              </div>

              <div className="space-y-4">
                <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                  <h3 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-2">
                    Risk Summary
                  </h3>
                  {stressTestMutation.data ? (
                    <CompactStressTest data={stressTestMutation.data} />
                  ) : (
                    <p className="text-[var(--mg-text-muted)]">
                      Running stress test...
                    </p>
                  )}
                </div>

                <div className="bg-white/[0.02] border border-[var(--mg-border)] rounded-lg p-4">
                  <h3 className="text-sm font-semibold text-[var(--mg-text-muted)] mb-2">
                    Scenarios
                  </h3>
                  <div className="space-y-2 text-xs text-[var(--mg-text-muted)]">
                    <div>• Market Crash (-30%)</div>
                    <div>• Tech Sector Correction (-40%)</div>
                    <div>• Bull Market (+25%)</div>
                    <div>• Interest Rate Shock</div>
                    <div>• Geopolitical Event</div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
