"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { useSession } from "next-auth/react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  Building,
  Calculator,
  History,
  Info,
  Save,
  Search,
  Wallet,
  PlusCircle,
} from "lucide-react";
import {
  antdMoneyFormatter,
  antdMoneyParser,
} from "@/lib/format/money-input";
import {
  Select,
  InputNumber,
  Input,
  Button,
  Table,
  Badge,
  message,
  Modal,
  Empty,
} from "antd";
import Link from "next/link";
import { useTradingPortfolios } from "@/features/trading/queries/use-trading-portfolios";
import { useTradingPositions } from "@/features/trading/queries/use-trading-positions";
import { upsertPriceOverride } from "@/lib/api/market-data";
import type { TradingPosition, AssetClass } from "@/lib/api/admin/types";

export default function AssetAppraisalsPage() {
  const t = useTranslations("AdminAppraisals");
  const tc = useTranslations("Common");
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const queryClient = useQueryClient();

  const [portfolioId, setPortfolioId] = React.useState<string | null>(null);
  const [selectedPosition, setSelectedPosition] =
    React.useState<TradingPosition | null>(null);
  const [newPrice, setNewPrice] = React.useState<number | null>(null);
  const [reason, setReason] = React.useState<string>("");
  const [isModalOpen, setIsModalOpen] = React.useState(false);

  const portfoliosQuery = useTradingPortfolios(null); // Fetch all portfolios initially
  const positionsQuery = useTradingPositions(portfolioId);

  React.useEffect(() => {
    if (
      !portfolioId &&
      portfoliosQuery.data &&
      portfoliosQuery.data.length > 0
    ) {
      setPortfolioId(portfoliosQuery.data[0].portfolioId);
    }
  }, [portfolioId, portfoliosQuery.data]);

  const appraisalMutation = useMutation({
    mutationFn: (data: { symbol: string; price: number; reason: string }) =>
      upsertPriceOverride(
        { symbol: data.symbol, overridePrice: data.price, reason: data.reason },
        accessToken ?? "",
      ),
    onSuccess: () => {
      message.success(t("successUpdate"));
      queryClient.invalidateQueries({ queryKey: ["admin", "market"] });
      setIsModalOpen(false);
      setSelectedPosition(null);
      setNewPrice(null);
      setReason("");
    },
    onError: (err: any) => {
      message.error(
        t("failedUpdate") + ": " + (err.message || "Unknown error"),
      );
    },
  });

  const illiquidPositions = React.useMemo(() => {
    if (!positionsQuery.data) return [];
    return positionsQuery.data.filter((p) => {
      const cls = (p.assetClass || "").toString().toLowerCase();
      return cls === "realestate" || cls === "other";
    });
  }, [positionsQuery.data]);

  const handleOpenAppraisal = (pos: TradingPosition) => {
    setSelectedPosition(pos);
    setNewPrice(pos.avgCost); // Default to avg cost if no current price available
    setReason("");
    setIsModalOpen(true);
  };

  const handleUpdate = () => {
    if (!selectedPosition || newPrice === null || !reason.trim()) {
      message.warning(t("fillRequired"));
      return;
    }
    appraisalMutation.mutate({
      symbol: selectedPosition.symbol,
      price: newPrice,
      reason: reason.trim(),
    });
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-1">
        <h1 className="mg-heading-lg tracking-tight">
          {t("title")}
        </h1>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          {t("subtitle")}
        </p>
      </div>

      <div className="mg-card">
        <div className="flex items-center gap-4 mb-6">
          <div className="flex-1 max-w-md space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("selectPortfolio")}
            </label>
            <Select
              className="w-full sf-antd-select"
              placeholder={t("selectPortfolioPlaceholder")}
              loading={portfoliosQuery.isLoading}
              value={portfolioId}
              onChange={setPortfolioId}
              options={portfoliosQuery.data?.map((p) => ({
                value: p.portfolioId,
                label: `${p.portfolioId.slice(0, 8)} • ${p.name || "Default Portfolio"}`,
              }))}
            />
          </div>
        </div>

        <div className="overflow-hidden rounded-xl border border-[var(--mg-border-ghost)] bg-[var(--mg-bg-subtle)]">
          <Table
            dataSource={illiquidPositions}
            loading={positionsQuery.isLoading}
            rowKey="symbol"
            pagination={false}
            className="sf-antd-table"
            columns={[
              {
                title: t("colAsset"),
                dataIndex: "symbol",
                key: "symbol",
                render: (symbol: string, record: TradingPosition) => (
                  <div className="flex items-center gap-3">
                    <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-[var(--mg-bg-subtle)]">
                      {record.assetClass === "RealEstate" ? (
                        <Building className="w-4 h-4 text-purple-400" />
                      ) : (
                        <Calculator className="w-4 h-4 text-gray-400" />
                      )}
                    </div>
                    <div>
                      <div className="text-xs font-bold text-[var(--mg-text-primary)] uppercase tracking-wider">
                        {symbol}
                      </div>
                      <div className="text-[10px] text-[var(--mg-text-muted)]">
                        {record.assetClass}
                      </div>
                    </div>
                  </div>
                ),
              },
              {
                title: t("colQuantity"),
                dataIndex: "quantity",
                key: "quantity",
                align: "right",
                render: (qty: number) => (
                  <span className="text-xs font-bold text-[var(--mg-text-primary)] mg-data">
                    {qty.toLocaleString()}
                  </span>
                ),
              },
              {
                title: t("colAvgCost"),
                dataIndex: "avgCost",
                key: "avgCost",
                align: "right",
                render: (cost: number) => (
                  <span className="text-xs text-[var(--mg-text-secondary)] mg-data">
                    {cost.toLocaleString()}
                  </span>
                ),
              },
              {
                title: t("colActions"),
                key: "actions",
                align: "right",
                render: (_: any, record: TradingPosition) => (
                  <Button
                    type="text"
                    className="text-[var(--mg-accent-start)] hover:text-[var(--mg-text-primary)] hover:bg-[var(--mg-accent-start)]/20 text-[10px] font-bold uppercase tracking-widest"
                    onClick={() => handleOpenAppraisal(record)}
                  >
                    {t("updatePrice")}
                  </Button>
                ),
              },
            ]}
            locale={{
              emptyText: (
                <div className="py-12 flex flex-col items-center justify-center text-center">
                  <div className="w-16 h-16 rounded-2xl bg-[var(--mg-bg-subtle)] flex items-center justify-center mb-4">
                    <Building className="w-8 h-8 text-[var(--mg-text-muted)] opacity-20" />
                  </div>
                  <h3 className="text-sm font-bold text-[var(--mg-text-primary)] mb-1">
                    {portfolioId
                      ? t("noIlliquidAssets")
                      : t("selectPortfolioFirst")}
                  </h3>
                  <p className="text-xs text-[var(--mg-text-muted)] max-w-xs mb-6">
                    {portfolioId
                      ? (t("noIlliquidAssetsHint") ??
                        "Only positions marked as Real Estate or Other appear here for manual appraisal.")
                      : (t("selectPortfolioHint") ??
                        "Please select a portfolio to manage its manual appraisals.")}
                  </p>
                  {portfolioId && (
                    <Link href="/admin/orders">
                      <Button
                        type="primary"
                        icon={<PlusCircle className="w-4 h-4" />}
                        className="mg-button-primary h-9 px-4 text-xs font-bold"
                      >
                        {t("createNewAssetOrder") ?? "Create Asset Order"}
                      </Button>
                    </Link>
                  )}
                </div>
              ),
            }}
          />
        </div>
      </div>

      <Modal
        title={
          <div className="flex items-center gap-2">
            <Building className="w-4 h-4 text-[var(--mg-accent-start)]" />
            <span>{t("modalTitle")}</span>
          </div>
        }
        open={isModalOpen}
        onCancel={() => setIsModalOpen(false)}
        onOk={handleUpdate}
        confirmLoading={appraisalMutation.isPending}
        okText={t("submitAppraisal")}
        cancelText={tc("cancel")}
        centered
        className="mg-modal"
      >
        <div className="space-y-4 py-4">
          <div className="p-3 rounded-lg bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] flex items-start gap-3">
            <Info className="w-4 h-4 text-blue-400 shrink-0 mt-0.5" />
            <div className="text-xs text-[var(--mg-text-secondary)]">
              {t("appraisalNotice")}
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("asset")}
            </label>
            <div className="h-10 flex items-center px-4 bg-[var(--mg-bg-subtle)] rounded-xl border border-[var(--mg-border)] text-sm font-bold text-[var(--mg-text-primary)]">
              {selectedPosition?.symbol} ({selectedPosition?.assetClass})
            </div>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
                {t("currentAvgCost")}
              </label>
              <div className="h-10 flex items-center px-4 bg-[var(--mg-bg-subtle)] rounded-xl border border-[var(--mg-border)] text-sm text-[var(--mg-text-muted)] mg-data">
                {selectedPosition?.avgCost.toLocaleString()}
              </div>
            </div>
            <div className="space-y-1.5">
              <label className="text-[10px] font-bold text-[var(--mg-accent-start)] uppercase tracking-widest">
                {t("newPrice")}
              </label>
              <InputNumber
                className="w-full sf-antd-input-number h-10"
                min={0}
                value={newPrice}
                onChange={(val) => setNewPrice(val)}
                formatter={antdMoneyFormatter}
                parser={(value) => {
                  const raw = antdMoneyParser(value);
                  return raw === "" ? NaN : Number(raw);
                }}
                placeholder="0.00"
              />
            </div>
          </div>

          <div className="space-y-1.5">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("reason")}
            </label>
            <Input.TextArea
              rows={3}
              className="sf-antd-input"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder={t("reasonPlaceholder")}
            />
          </div>
        </div>
      </Modal>
    </div>
  );
}
