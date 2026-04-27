"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { Select } from "antd";
import { useFundsSummary } from "@/features/admin-ops/queries/use-funds-summary";
import { FundRagPanel } from "@/features/admin-ops/components/fund-rag-panel";
import { Search, FileText } from "lucide-react";

export default function AdminAiRagPage() {
  const t = useTranslations("AdminFundRag");
  const fundsQuery = useFundsSummary();
  const [fundId, setFundId] = React.useState<string | null>(null);

  React.useEffect(() => {
    if (!fundId && fundsQuery.data && fundsQuery.data.length > 0) {
      setFundId(fundsQuery.data[0].fundId);
    }
  }, [fundId, fundsQuery.data]);

  const selectedFund =
    fundsQuery.data?.find((fund) => fund.fundId === fundId) ?? null;

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold text-white tracking-tight">
          {t("title") || "Financial RAG"}
        </h2>
        <p className="text-sm text-[var(--mg-text-secondary)]">
          {t("subtitle") ||
            "AI-powered document analysis for fund portfolios. Ask questions about fund documents and get instant answers."}
        </p>
      </div>

      <div className="mg-card space-y-4">
        <div className="flex items-center gap-3">
          <div className="w-9 h-9 rounded-xl bg-[var(--mg-accent-start)]/10 flex items-center justify-center text-[var(--mg-accent-start)]">
            <Search className="w-5 h-5" />
          </div>
          <div className="flex-1 min-w-0">
            <label className="text-[10px] font-bold text-[var(--mg-text-muted)] uppercase tracking-widest block mb-1.5">
              {t("selectFund") || "Select Fund"}
            </label>
            <div className="sf-antd-select max-w-sm">
              <Select
                className="w-full"
                showSearch
                placeholder={
                  fundsQuery.isLoading
                    ? t("loadingFunds") || "Loading funds..."
                    : (t("selectFund") || "Select Fund")
                }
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
        </div>

        {!fundId && (
          <div className="flex flex-col items-center justify-center py-16 opacity-50">
            <FileText className="w-12 h-12 mb-3 text-[var(--mg-text-muted)]" />
            <p className="text-sm font-bold text-[var(--mg-text-muted)] uppercase tracking-widest">
              {t("selectFundPrompt") || "Select a fund to begin"}
            </p>
          </div>
        )}
      </div>

      {selectedFund && (
        <FundRagPanel fundId={selectedFund.fundId} fundName={selectedFund.name} />
      )}
    </section>
  );
}
