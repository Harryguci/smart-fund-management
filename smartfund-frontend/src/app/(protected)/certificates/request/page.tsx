"use client";

import { useEffect, useMemo, useState } from "react";
import { useTranslations } from "next-intl";
import Link from "next/link";
import type { Route } from "next";
import { Select } from "antd";
import {
  useInvestorCertificatePositionsAllFunds,
  useInvestorFundSummaries,
  useSubmitInvestorCertificateRequest,
} from "@/features/investor/queries/use-investor-balances";
import type { CertificateMovementType } from "@/lib/api/investor-balances-types";
import { ArrowLeft, Briefcase, CheckCircle, CirclePlus, FileText } from "lucide-react";

function formatCurrency(amount: number, currency = "VND") {
  return new Intl.NumberFormat("vi-VN", {
    style: "currency",
    currency,
    maximumFractionDigits: 2,
  }).format(amount);
}

export default function CertificateRequestPage() {
  const t = useTranslations("Certificates");

  const [step, setStep] = useState<1 | 2 | 3>(1);
  const [requestType, setRequestType] = useState<CertificateMovementType>("Issuance");
  const [fundId, setFundId] = useState("");
  const [units, setUnits] = useState("");
  const [referenceId, setReferenceId] = useState("");
  const [note, setNote] = useState("");

  const submitRequestMutation = useSubmitInvestorCertificateRequest();
  const positionsQuery = useInvestorCertificatePositionsAllFunds();
  const fundSummariesQuery = useInvestorFundSummaries();

  const fundOptions = useMemo(() => {
    const summaries = fundSummariesQuery.data ?? [];
    const positionsByFundId = new Map(
      (positionsQuery.data ?? []).map((position) => [position.fundId, position]),
    );

    if (summaries.length > 0) {
      return summaries.map((fund) => {
        const position = positionsByFundId.get(fund.fundId);
        const balanceSuffix = position
          ? ` · ${position.unitsBalance.toLocaleString("en-US")} ${t("unitsLabel")}`
          : "";

        return {
          value: fund.fundId,
          label: `${fund.fundId} · ${fund.name} · ${formatCurrency(fund.nav, fund.currency)}${balanceSuffix}`,
        };
      });
    }

    if ((positionsQuery.data ?? []).length > 0) {
      return positionsQuery.data!.map((position) => ({
        value: position.fundId,
        label: `${position.fundId} (${position.unitsBalance.toLocaleString("en-US")} ${t("unitsLabel")})`,
      }));
    }

    return [];
  }, [fundSummariesQuery.data, positionsQuery.data, t]);

  useEffect(() => {
    if (!fundId && fundOptions.length > 0) {
      setFundId(fundOptions[0].value);
    }
  }, [fundId, fundOptions]);

  const selectedFundSummary = useMemo(
    () => (fundSummariesQuery.data ?? []).find((fund) => fund.fundId === fundId) ?? null,
    [fundId, fundSummariesQuery.data],
  );

  const selectedFundPosition = useMemo(
    () => (positionsQuery.data ?? []).find((position) => position.fundId === fundId) ?? null,
    [fundId, positionsQuery.data],
  );

  const numericUnits = Number(units);
  const unitPrice = selectedFundSummary?.nav ?? 0;
  const currency = selectedFundSummary?.currency ?? "VND";
  const calculatedAmount = numericUnits > 0 && unitPrice > 0 ? numericUnits * unitPrice : 0;

  const canSubmitRequest =
    !!fundId &&
    numericUnits > 0 &&
    calculatedAmount > 0 &&
    !!selectedFundSummary;

  const handleNextStep = () => {
    if (step === 1 && !canSubmitRequest) {
      alert(t("pleaseFillRequired"));
      return;
    }
    if (step < 3) {
      setStep((step + 1) as 1 | 2 | 3);
    }
  };

  const handlePreviousStep = () => {
    if (step > 1) {
      setStep((step - 1) as 1 | 2 | 3);
    }
  };

  const handleSubmit = () => {
    if (!canSubmitRequest) {
      alert(t("pleaseFillRequired"));
      return;
    }

    submitRequestMutation.mutate({
      type: requestType,
      fundId,
      units: numericUnits,
      amount: calculatedAmount,
      currency,
      referenceId: referenceId.trim() || undefined,
      note: note.trim() || undefined,
    });
  };

  return (
    <section className="space-y-8">
      <div className="flex flex-col gap-2">
        <div className="flex items-center gap-3">
          <Link
            href={"/certificates" as Route}
            className="rounded-lg border border-[var(--mg-border)] p-2 transition-colors hover:border-[var(--mg-border-strong)]"
          >
            <ArrowLeft className="h-4 w-4" />
          </Link>
          <div>
            <h2 className="mg-heading-lg tracking-tight">{t("newInvestment")}</h2>
            <p className="mt-1 text-sm text-[var(--mg-text-secondary)]">{t("requestSubtitle")}</p>
          </div>
        </div>
      </div>

      <div className="mg-card">
        <div className="mb-8 flex items-center justify-between">
          <div className={`flex items-center gap-3 ${step >= 1 ? "text-[var(--mg-text-primary)]" : "text-[var(--mg-text-muted)]"}`}>
            <div className={`flex h-8 w-8 items-center justify-center rounded-full ${
              step >= 1 ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)]" : "bg-[var(--mg-border-ghost)]"
            }`}>
              1
            </div>
            <span className="text-sm font-medium">{t("step1")}</span>
          </div>
          <div className={`mx-4 h-1 flex-1 ${step >= 2 ? "bg-[var(--mg-accent-start)]" : "bg-[var(--mg-border-ghost)]"}`} />
          <div className={`flex items-center gap-3 ${step >= 2 ? "text-[var(--mg-text-primary)]" : "text-[var(--mg-text-muted)]"}`}>
            <div className={`flex h-8 w-8 items-center justify-center rounded-full ${
              step >= 2 ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)]" : "bg-[var(--mg-border-ghost)]"
            }`}>
              2
            </div>
            <span className="text-sm font-medium">{t("step2")}</span>
          </div>
          <div className={`mx-4 h-1 flex-1 ${step >= 3 ? "bg-[var(--mg-accent-start)]" : "bg-[var(--mg-border-ghost)]"}`} />
          <div className={`flex items-center gap-3 ${step >= 3 ? "text-[var(--mg-text-primary)]" : "text-[var(--mg-text-muted)]"}`}>
            <div className={`flex h-8 w-8 items-center justify-center rounded-full ${
              step >= 3 ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)]" : "bg-[var(--mg-border-ghost)]"
            }`}>
              3
            </div>
            <span className="text-sm font-medium">{t("step3")}</span>
          </div>
        </div>

        {step === 1 && (
          <div className="space-y-6">
            <h3 className="mg-heading">{t("requestDetails")}</h3>
            <div className="grid gap-4 md:grid-cols-2">
              <div>
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("requestType")} *
                </label>
                <select
                  value={requestType}
                  onChange={(e) => setRequestType(e.target.value as CertificateMovementType)}
                  className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                >
                  <option value="Issuance">{t("issuance")}</option>
                  <option value="Redemption">{t("redemption")}</option>
                </select>
              </div>
              <div>
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("fund")} *
                </label>
                <Select
                  value={fundId || undefined}
                  onChange={setFundId}
                  options={fundOptions}
                  className="w-full"
                  size="large"
                  placeholder={t("selectFundPlaceholder")}
                  loading={fundSummariesQuery.isLoading || positionsQuery.isLoading}
                  disabled={fundSummariesQuery.isLoading || positionsQuery.isLoading}
                />
                {fundSummariesQuery.isLoading && (
                  <p className="mt-1 text-xs text-[var(--mg-text-muted)]">{t("loadingAvailableFunds")}</p>
                )}
                {(fundSummariesQuery.error || positionsQuery.error) && (
                  <p className="mt-1 text-xs text-rose-400">{t("failedToLoadFunds")}</p>
                )}
              </div>
              <div>
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("units")} *
                </label>
                <input
                  value={units}
                  onChange={(e) => setUnits(e.target.value)}
                  type="number"
                  min="0"
                  step="0.000001"
                  className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                  placeholder="100"
                />
              </div>
              <div>
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("unitPrice")} ({currency})
                </label>
                <input
                  value={unitPrice > 0 ? unitPrice.toFixed(6) : ""}
                  readOnly
                  className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-border-ghost)] px-3 text-sm text-[var(--mg-text-primary)]"
                  placeholder={t("priceUnavailable")}
                />
                {selectedFundSummary ? (
                  <p className="mt-1 text-xs text-[var(--mg-text-muted)]">
                    {t("navDate", {
                      date: new Date(selectedFundSummary.navDate).toLocaleDateString("en-GB"),
                    })}
                  </p>
                ) : null}
              </div>
              <div>
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("amount")} ({currency}) *
                </label>
                <input
                  value={calculatedAmount > 0 ? calculatedAmount.toFixed(2) : ""}
                  readOnly
                  className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-border-ghost)] px-3 text-sm text-[var(--mg-text-primary)]"
                  placeholder="0"
                />
                <p className="mt-1 text-xs text-[var(--mg-text-muted)]">{t("amountAutoCalculated")}</p>
              </div>
              <div>
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("currentHoldings")}
                </label>
                <input
                  value={
                    selectedFundPosition
                      ? `${selectedFundPosition.unitsBalance.toLocaleString("en-US")} ${t("unitsLabel")}`
                      : t("noCurrentHoldings")
                  }
                  readOnly
                  className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-border-ghost)] px-3 text-sm text-[var(--mg-text-primary)]"
                />
              </div>
              <div className="md:col-span-2">
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("referenceId")}
                </label>
                <input
                  value={referenceId}
                  onChange={(e) => setReferenceId(e.target.value)}
                  className="h-10 w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                  placeholder={t("optional")}
                />
              </div>
              <div className="md:col-span-2">
                <label className="mb-2 block text-sm text-[var(--mg-text-secondary)]">
                  {t("note")}
                </label>
                <textarea
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                  rows={3}
                  className="w-full resize-none rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)]"
                  placeholder={t("optional")}
                />
              </div>
            </div>
            <div className="flex justify-end">
              <button onClick={handleNextStep} className="mg-btn-primary px-6 py-2.5 text-sm">
                {t("next")}
              </button>
            </div>
          </div>
        )}

        {step === 2 && (
          <div className="space-y-6">
            <h3 className="mg-heading">{t("reviewConfirm")}</h3>
            <div className="mg-card bg-[var(--mg-bg-subtle)]">
              <div className="space-y-4">
                <div className="flex items-center justify-between">
                  <span className="text-sm text-[var(--mg-text-secondary)]">{t("requestType")}:</span>
                  <span className="text-sm font-semibold text-[var(--mg-text-primary)]">
                    {requestType === "Issuance" ? t("issuance") : t("redemption")}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-sm text-[var(--mg-text-secondary)]">{t("fund")}:</span>
                  <span className="text-sm font-semibold text-[var(--mg-text-primary)]">{fundId}</span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-sm text-[var(--mg-text-secondary)]">{t("unitPrice")}:</span>
                  <span className="text-sm font-semibold text-[var(--mg-text-primary)]">
                    {unitPrice > 0 ? formatCurrency(unitPrice, currency) : t("priceUnavailable")}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-sm text-[var(--mg-text-secondary)]">{t("units")}:</span>
                  <span className="text-sm font-semibold text-[var(--mg-text-primary)]">
                    {numericUnits > 0 ? numericUnits.toLocaleString("en-US") : "0"}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-sm text-[var(--mg-text-secondary)]">{t("amount")}:</span>
                  <span className="text-sm font-semibold text-[var(--mg-text-primary)]">
                    {calculatedAmount > 0 ? formatCurrency(calculatedAmount, currency) : `0 ${currency}`}
                  </span>
                </div>
                {referenceId && (
                  <div className="flex items-center justify-between">
                    <span className="text-sm text-[var(--mg-text-secondary)]">{t("referenceId")}:</span>
                    <span className="text-sm font-semibold text-[var(--mg-text-primary)]">{referenceId}</span>
                  </div>
                )}
                {note && (
                  <div className="flex items-start justify-between">
                    <span className="text-sm text-[var(--mg-text-secondary)]">{t("note")}:</span>
                    <span className="max-w-xs text-right text-sm font-semibold text-[var(--mg-text-primary)]">{note}</span>
                  </div>
                )}
              </div>
            </div>
            <div className="flex items-center gap-3 rounded-lg border border-amber-500/20 bg-amber-500/10 p-4">
              <CheckCircle className="h-5 w-5 text-amber-400" />
              <p className="text-sm text-amber-300">{t("reviewWarning")}</p>
            </div>
            <div className="flex justify-between">
              <button onClick={handlePreviousStep} className="mg-btn-secondary px-6 py-2.5 text-sm">
                {t("back")}
              </button>
              <button onClick={handleNextStep} className="mg-btn-primary px-6 py-2.5 text-sm">
                {t("confirm")}
              </button>
            </div>
          </div>
        )}

        {step === 3 && (
          <div className="space-y-6">
            <h3 className="mg-heading">{t("submission")}</h3>
            {submitRequestMutation.isPending ? (
              <div className="py-12 text-center">
                <div className="inline-block h-12 w-12 animate-spin rounded-full border-4 border-[var(--mg-accent-start)] border-t-transparent" />
                <p className="mt-4 text-sm text-[var(--mg-text-secondary)]">{t("submitting")}</p>
              </div>
            ) : submitRequestMutation.isSuccess ? (
              <div className="py-12 text-center">
                <div className="mb-4 inline-flex h-16 w-16 items-center justify-center rounded-full bg-emerald-500/20">
                  <CheckCircle className="h-8 w-8 text-emerald-400" />
                </div>
                <h4 className="mg-heading mb-2">{t("successTitle")}</h4>
                <p className="mb-6 text-sm text-[var(--mg-text-secondary)]">{t("successMessage")}</p>
                <div className="flex flex-col justify-center gap-3 sm:flex-row">
                  <Link href={"/certificates" as Route} className="mg-btn-secondary px-6 py-2.5 text-sm">
                    {t("backToDashboard")}
                  </Link>
                  <button
                    onClick={() => {
                      setStep(1);
                      setUnits("");
                      setReferenceId("");
                      setNote("");
                    }}
                    className="mg-btn-primary px-6 py-2.5 text-sm"
                  >
                    {t("newRequest")}
                  </button>
                </div>
              </div>
            ) : submitRequestMutation.isError ? (
              <div className="py-12 text-center">
                <div className="mb-4 inline-flex h-16 w-16 items-center justify-center rounded-full bg-rose-500/20">
                  <FileText className="h-8 w-8 text-rose-400" />
                </div>
                <h4 className="mg-heading mb-2">{t("errorTitle")}</h4>
                <p className="mb-6 text-sm text-[var(--mg-text-secondary)]">{t("errorMessage")}</p>
                <div className="flex flex-col justify-center gap-3 sm:flex-row">
                  <button onClick={handlePreviousStep} className="mg-btn-secondary px-6 py-2.5 text-sm">
                    {t("back")}
                  </button>
                  <button onClick={handleSubmit} className="mg-btn-primary px-6 py-2.5 text-sm">
                    {t("tryAgain")}
                  </button>
                </div>
              </div>
            ) : (
              <div className="py-12 text-center">
                <div className="mb-4 inline-flex h-16 w-16 items-center justify-center rounded-full bg-blue-500/20">
                  <CirclePlus className="h-8 w-8 text-blue-400" />
                </div>
                <h4 className="mg-heading mb-2">{t("readyToSubmit")}</h4>
                <p className="mb-6 text-sm text-[var(--mg-text-secondary)]">{t("submitDescription")}</p>
                <div className="flex flex-col justify-center gap-3 sm:flex-row">
                  <button onClick={handlePreviousStep} className="mg-btn-secondary px-6 py-2.5 text-sm">
                    {t("back")}
                  </button>
                  <button onClick={handleSubmit} className="mg-btn-primary px-6 py-2.5 text-sm">
                    {t("submitRequest")}
                  </button>
                </div>
              </div>
            )}
          </div>
        )}
      </div>

      <div className="mg-card">
        <h3 className="mb-4 text-sm font-semibold text-[var(--mg-text-primary)]">{t("needHelp")}</h3>
        <div className="grid gap-4 md:grid-cols-3">
          <div className="rounded-lg border border-[var(--mg-border)] p-4">
            <Briefcase className="mb-2 h-5 w-5 text-[var(--mg-accent-start)]" />
            <p className="mb-1 text-sm font-medium text-[var(--mg-text-primary)]">{t("help1Title")}</p>
            <p className="text-xs text-[var(--mg-text-secondary)]">{t("help1Desc")}</p>
          </div>
          <div className="rounded-lg border border-[var(--mg-border)] p-4">
            <FileText className="mb-2 h-5 w-5 text-[var(--mg-accent-start)]" />
            <p className="mb-1 text-sm font-medium text-[var(--mg-text-primary)]">{t("help2Title")}</p>
            <p className="text-xs text-[var(--mg-text-secondary)]">{t("help2Desc")}</p>
          </div>
          <div className="rounded-lg border border-[var(--mg-border)] p-4">
            <CheckCircle className="mb-2 h-5 w-5 text-[var(--mg-accent-start)]" />
            <p className="mb-1 text-sm font-medium text-[var(--mg-text-primary)]">{t("help3Title")}</p>
            <p className="text-xs text-[var(--mg-text-secondary)]">{t("help3Desc")}</p>
          </div>
        </div>
      </div>
    </section>
  );
}
