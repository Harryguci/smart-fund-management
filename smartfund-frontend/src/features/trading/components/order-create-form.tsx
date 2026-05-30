"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useQuery } from "@tanstack/react-query";
import { AutoComplete, Input, Select } from "antd";
import { MoneyInput } from "@/components/money-input";
import type { CreateTradingOrderRequest } from "@/lib/api/admin/trading";
import type { AssetClass } from "@/lib/api/admin/types";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { useTradingPortfolios } from "@/features/trading/queries/use-trading-portfolios";
import { useTradingPositions } from "@/features/trading/queries/use-trading-positions";
import { listMarketSymbols } from "@/lib/api/market-data";
import {
  ASSET_CLASS_OPTIONS,
  filterSymbolSuggestions,
  isIlliquid,
  isListedAssetClass,
} from "@/features/trading/lib/order-workflow";
import { assetClassLabel } from "@/features/trading/lib/order-labels";

export type OrderCreateFormProps = {
  isLoading: boolean;
  errorMessage: string | null;
  submitLabel?: string;
  onCancel?: () => void;
  onSubmit: (payload: CreateTradingOrderRequest) => void;
};

export function OrderCreateForm(props: OrderCreateFormProps) {
  const t = useTranslations("AdminOrders");
  const tc = useTranslations("Common");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;

  const [fundId, setFundId] = React.useState<string | null>(null);
  const [side, setSide] = React.useState<"Buy" | "Sell">("Buy");
  const [symbol, setSymbol] = React.useState("");
  const [assetClass, setAssetClass] = React.useState<AssetClass>("Stock");
  const [orderType, setOrderType] = React.useState<
    CreateTradingOrderRequest["orderType"]
  >("Market");
  const [quantity, setQuantity] = React.useState<number>(0);
  const [limitPrice, setLimitPrice] = React.useState<number | "">("");
  const [stopPrice, setStopPrice] = React.useState<number | "">("");
  const [trailingStopPercent, setTrailingStopPercent] = React.useState<
    number | ""
  >("");
  const [timeInForce, setTimeInForce] = React.useState<string>("Day");
  const [settlementDate, setSettlementDate] = React.useState<string>("");
  const [notes, setNotes] = React.useState<string>("");

  const fundsQuery = useFundsSummary();
  const portfoliosQuery = useTradingPortfolios(fundId);
  const portfolioCount = portfoliosQuery.data?.length ?? 0;
  const hasExactlyOnePortfolio = portfolioCount === 1;
  const selectedPortfolioId = hasExactlyOnePortfolio
    ? (portfoliosQuery.data?.[0]?.portfolioId ?? "")
    : "";

  const positionsQuery = useTradingPositions(
    selectedPortfolioId ? selectedPortfolioId : null,
  );
  const symbolsInventoryQuery = useQuery({
    queryKey: ["market-data", "symbols", "order-create"],
    queryFn: () => listMarketSymbols(accessToken!),
    enabled: Boolean(accessToken),
    staleTime: 60_000,
  });

  const sellablePositions = React.useMemo(
    () =>
      (positionsQuery.data ?? []).filter(
        (p) => p.quantity > 0 && p.symbol.trim().length > 0,
      ),
    [positionsQuery.data],
  );

  const tradableSymbols = React.useMemo(() => {
    const fromRegistry = (symbolsInventoryQuery.data ?? [])
      .filter((s) => s.isActive)
      .map((s) => s.symbol.trim().toUpperCase())
      .filter(Boolean);
    if (fromRegistry.length > 0) {
      return [...new Set(fromRegistry)].sort();
    }
    return [...new Set(sellablePositions.map((p) => p.symbol.toUpperCase()))].sort();
  }, [symbolsInventoryQuery.data, sellablePositions]);

  const symbolAutocompleteOptions = React.useMemo(
    () =>
      filterSymbolSuggestions(tradableSymbols, symbol).map((s) => ({
        value: s,
      })),
    [tradableSymbols, symbol],
  );

  const selectedHolding = React.useMemo(
    () =>
      sellablePositions.find(
        (p) => p.symbol.toUpperCase() === symbol.trim().toUpperCase(),
      ) ?? null,
    [sellablePositions, symbol],
  );

  React.useEffect(() => {
    setSymbol("");
    setQuantity(0);
  }, [side, selectedPortfolioId]);

  React.useEffect(() => {
    if (side === "Buy" && isIlliquid(assetClass)) {
      setSymbol((prev) => prev.trim());
    }
  }, [assetClass, side]);

  const useIlliquidInput = side === "Buy" && isIlliquid(assetClass);
  const useMarketAutocomplete = side === "Buy" && isListedAssetClass(assetClass);

  const needsLimitPrice = orderType === "Limit" || orderType === "StopLimit";
  const needsStopPrice =
    orderType === "Stop" ||
    orderType === "StopLimit" ||
    orderType === "TrailingStop";
  const needsTrailingPercent = orderType === "TrailingStop";

  const sellQtyValid =
    side !== "Sell" ||
    !selectedHolding ||
    (quantity > 0 && quantity <= selectedHolding.quantity);

  const canSubmit =
    selectedPortfolioId.length > 0 &&
    symbol.trim().length > 0 &&
    quantity > 0 &&
    sellQtyValid &&
    (side !== "Sell" || sellablePositions.length > 0) &&
    (!needsLimitPrice || limitPrice !== "") &&
    (!needsStopPrice || stopPrice !== "") &&
    (!needsTrailingPercent || trailingStopPercent !== "");

  const portfolioConstraintMessage =
    !fundId || portfoliosQuery.isLoading
      ? null
      : portfoliosQuery.error
        ? t("failedPortfoliosFund")
        : portfolioCount === 0
          ? t("noPortfoliosFund")
          : portfolioCount > 1
            ? t("multiplePortfoliosFund")
            : null;

  const handleSubmit = () => {
    if (!canSubmit) return;
    props.onSubmit({
      portfolioId: selectedPortfolioId,
      side,
      symbol: useIlliquidInput ? symbol.trim() : symbol.trim().toUpperCase(),
      assetClass,
      orderType,
      quantity,
      limitPrice: needsLimitPrice
        ? limitPrice === ""
          ? null
          : limitPrice
        : null,
      notes: notes.trim() ? notes : null,
      timeInForce,
      stopPrice: needsStopPrice
        ? stopPrice === ""
          ? null
          : stopPrice
        : null,
      trailingStopPercent: needsTrailingPercent
        ? trailingStopPercent === ""
          ? null
          : trailingStopPercent
        : null,
      settlementDate: settlementDate || null,
    });
  };

  return (
    <div className="space-y-4">
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <div className="space-y-1.5 min-w-0">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("labelFund")}
          </label>
          <div className="sf-antd-select min-w-0">
            <Select
              className="w-full"
              showSearch
              placeholder={
                fundsQuery.isLoading ? t("loadingFunds") : t("selectFund")
              }
              notFoundContent={t("selectNotFound")}
              value={fundId ?? undefined}
              onChange={setFundId}
              optionFilterProp="label"
              filterOption={(input, option) => {
                const label = String(option?.label ?? "").toLowerCase();
                return label.includes(input.toLowerCase());
              }}
              options={(fundsQuery.data ?? []).map((f) => ({
                value: f.fundId,
                label: `${f.fundId} • ${f.name}`,
              }))}
            />
          </div>
        </div>

        <div className="space-y-1.5 min-w-0">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("labelPortfolio")}
          </label>
          <div className="h-10 flex items-center gap-2 w-full min-w-0 bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4">
            {fundId && portfoliosQuery.isLoading ? (
              <div className="w-4 h-4 rounded-full border-2 border-[var(--mg-border-strong)] border-t-white animate-spin" />
            ) : fundId && portfoliosQuery.error ? (
              <span className="text-xs text-rose-400 truncate">
                {t("failedPortfoliosFund")}
              </span>
            ) : selectedPortfolioId ? (
              <>
                <span className="text-xs text-[var(--mg-text-primary)] font-bold shrink-0">
                  {selectedPortfolioId.slice(0, 8)}
                </span>
                <span className="text-[10px] text-[var(--mg-text-muted)] truncate">
                  {t("autoSelected")}
                </span>
              </>
            ) : (
              <span className="text-xs text-[var(--mg-text-muted)] truncate">
                {fundId ? t("noPortfoliosFund") : t("selectFundFirst")}
              </span>
            )}
          </div>
          {portfolioConstraintMessage && (
            <p
              className={`text-[10px] mt-1 ${
                portfolioCount > 1 ? "text-rose-400" : "text-amber-400"
              }`}
            >
              {portfolioConstraintMessage}
            </p>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("assetClass")}
          </label>
          <select
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all disabled:opacity-60"
            value={assetClass}
            disabled={side === "Sell" && Boolean(selectedHolding)}
            onChange={(e) => setAssetClass(e.target.value as AssetClass)}
          >
            {ASSET_CLASS_OPTIONS.map((ac) => (
              <option key={ac} value={ac}>
                {assetClassLabel(t, ac)}
              </option>
            ))}
          </select>
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {side === "Sell" ? t("labelSymbolSell") : t("labelSymbolBuy")}
          </label>
          {!selectedPortfolioId ? (
            <div className="h-10 flex items-center px-4 rounded-xl bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] text-xs text-[var(--mg-text-muted)]">
              {t("selectFundFirst")}
            </div>
          ) : side === "Sell" ? (
            <div className="sf-antd-select min-w-0">
              <Select
                className="w-full"
                showSearch
                placeholder={
                  positionsQuery.isLoading
                    ? t("loadingHoldings")
                    : t("selectHolding")
                }
                notFoundContent={t("selectNotFound")}
                value={symbol || undefined}
                disabled={positionsQuery.isLoading}
                onChange={(value) => {
                  const next = String(value);
                  setSymbol(next);
                  const pos = sellablePositions.find((p) => p.symbol === next);
                  if (pos) {
                    setAssetClass(pos.assetClass);
                    if (quantity > pos.quantity) setQuantity(pos.quantity);
                  }
                }}
                optionFilterProp="label"
                filterOption={(input, option) => {
                  const label = String(option?.label ?? "").toLowerCase();
                  return label.includes(input.toLowerCase());
                }}
                options={sellablePositions.map((p) => ({
                  value: p.symbol,
                  label: `${p.symbol} · ${p.quantity.toLocaleString()} · ${assetClassLabel(t, p.assetClass)}`,
                }))}
              />
            </div>
          ) : useIlliquidInput ? (
            <Input
              className="h-10 rounded-xl"
              value={symbol}
              onChange={(e) => setSymbol(e.target.value)}
              placeholder={t("assetIdentifierPlaceholder")}
            />
          ) : useMarketAutocomplete ? (
            <div className="sf-antd-select min-w-0">
              <AutoComplete
                className="w-full"
                value={symbol}
                options={symbolAutocompleteOptions}
                onChange={(value) => setSymbol(value.toUpperCase())}
                onSelect={(value) => setSymbol(String(value).toUpperCase())}
                placeholder={t("symbolSearchPlaceholder")}
                notFoundContent={
                  symbolsInventoryQuery.isLoading
                    ? t("loadingSymbols")
                    : t("selectNotFound")
                }
                filterOption={false}
              />
            </div>
          ) : (
            <Input
              className="h-10 rounded-xl"
              value={symbol}
              onChange={(e) => setSymbol(e.target.value.toUpperCase())}
              placeholder={t("symbolPlaceholder")}
            />
          )}
          {useIlliquidInput && (
            <p className="text-[10px] text-[var(--mg-text-muted)]">
              {t("assetIdentifierHint")}
            </p>
          )}
          {side === "Sell" &&
            selectedPortfolioId &&
            !positionsQuery.isLoading &&
            (sellablePositions.length === 0 ? (
              <p className="text-[10px] text-amber-400">{t("noHoldings")}</p>
            ) : selectedHolding ? (
              <p className="text-[10px] text-[var(--mg-text-muted)]">
                {t("availableQty")}:{" "}
                <span className="font-bold text-[var(--mg-text-secondary)]">
                  {selectedHolding.quantity.toLocaleString()}
                </span>
              </p>
            ) : null)}
        </div>
      </div>

      <div className="grid grid-cols-3 gap-3">
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("labelSide")}
          </label>
          <select
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={side}
            onChange={(e) => setSide(e.target.value as "Buy" | "Sell")}
          >
            <option value="Buy">{t("sideBuy")}</option>
            <option value="Sell">{t("sideSell")}</option>
          </select>
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("labelOrderType")}
          </label>
          <select
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={orderType}
            onChange={(e) =>
              setOrderType(
                e.target.value as CreateTradingOrderRequest["orderType"],
              )
            }
          >
            <option value="Market">{t("orderTypeMarket")}</option>
            <option value="Limit">{t("orderTypeLimit")}</option>
            <option value="Stop">{t("orderTypeStop")}</option>
            <option value="StopLimit">{t("orderTypeStopLimit")}</option>
            <option value="TrailingStop">{t("orderTypeTrailingStop")}</option>
          </select>
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("labelQuantity")}
          </label>
          <input
            type="number"
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={Number.isFinite(quantity) ? String(quantity) : ""}
            onChange={(e) => setQuantity(Number(e.target.value))}
            min={0}
            max={
              side === "Sell" && selectedHolding
                ? selectedHolding.quantity
                : undefined
            }
            step={
              assetClass === "Stock" || assetClass === "Bond" ? 1 : 0.0001
            }
          />
          {side === "Sell" &&
            selectedHolding &&
            quantity > selectedHolding.quantity && (
              <p className="text-[10px] text-rose-400">{t("qtyExceedsHolding")}</p>
            )}
        </div>
      </div>

      <div className="grid grid-cols-2 gap-3">
        {needsLimitPrice && (
          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("limitPrice")}
            </label>
            <MoneyInput
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={limitPrice === "" ? "" : limitPrice}
              onChange={(raw) => setLimitPrice(raw === "" ? "" : Number(raw))}
            />
          </div>
        )}
        {needsStopPrice && (
          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("stopPrice")}
            </label>
            <MoneyInput
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={stopPrice === "" ? "" : stopPrice}
              onChange={(raw) => setStopPrice(raw === "" ? "" : Number(raw))}
            />
          </div>
        )}
        {needsTrailingPercent && (
          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("trailingStopPercent")}
            </label>
            <input
              type="number"
              className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
              value={
                trailingStopPercent === "" ? "" : String(trailingStopPercent)
              }
              onChange={(e) =>
                setTrailingStopPercent(
                  e.target.value === "" ? "" : Number(e.target.value),
                )
              }
              min={0}
              max={100}
              step={0.1}
            />
          </div>
        )}
      </div>

      <div className="grid grid-cols-2 gap-3">
        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("labelTimeInForce")}
          </label>
          <select
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={timeInForce}
            onChange={(e) => setTimeInForce(e.target.value)}
          >
            <option value="Day">{t("tifDay")}</option>
            <option value="GTC">{t("tifGTC")}</option>
            <option value="IOC">{t("tifIOC")}</option>
            <option value="FOK">{t("tifFOK")}</option>
          </select>
        </div>

        <div className="space-y-1.5">
          <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
            {t("labelSettlementDate")}
          </label>
          <input
            type="date"
            className="h-10 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 text-xs text-[var(--mg-text-primary)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all"
            value={settlementDate}
            onChange={(e) => setSettlementDate(e.target.value)}
          />
        </div>
      </div>

      <div className="space-y-1.5">
        <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
          {t("notes")}
        </label>
        <textarea
          className="min-h-20 w-full bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] rounded-xl px-4 py-3 text-xs text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:border-[var(--mg-accent-start)] focus:outline-none transition-all resize-none"
          value={notes}
          onChange={(e) => setNotes(e.target.value)}
          placeholder={t("notesPlaceholder")}
        />
      </div>

      {props.errorMessage && (
        <p className="text-xs text-rose-400 font-medium">{props.errorMessage}</p>
      )}

      <div className="flex items-center justify-end gap-3 pt-2">
        {props.onCancel && (
          <button
            type="button"
            className="mg-button h-10 px-4 text-sm font-bold"
            onClick={props.onCancel}
            disabled={props.isLoading}
          >
            {tc("cancel")}
          </button>
        )}
        <button
          type="button"
          className="mg-button mg-button-primary h-10 px-5 text-sm font-bold disabled:opacity-50"
          disabled={!canSubmit || props.isLoading}
          onClick={handleSubmit}
        >
          {props.isLoading
            ? t("creating")
            : (props.submitLabel ?? t("createDraft"))}
        </button>
      </div>
    </div>
  );
}
