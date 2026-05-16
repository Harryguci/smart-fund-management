"use client";

import { useState, useMemo } from "react";
import { useTranslations } from "next-intl";
import Link from "next/link";
import type { Route } from "next";
import { Select } from "antd";
import { 
  useSubmitInvestorCertificateRequest,
  useInvestorCertificatePositionsAllFunds 
} from "@/features/investor/queries/use-investor-balances";
import type { CertificateMovementType } from "@/lib/api/investor-balances-types";
import { ArrowLeft, CirclePlus, Briefcase, FileText, CheckCircle } from "lucide-react";

export default function CertificateRequestPage() {
  const t = useTranslations("Certificates");
  
  const [step, setStep] = useState<1 | 2 | 3>(1);
  const [requestType, setRequestType] = useState<CertificateMovementType>("Issuance");
  const [fundId, setFundId] = useState("default-fund");
  const [units, setUnits] = useState("");
  const [amount, setAmount] = useState("");
  const [referenceId, setReferenceId] = useState("");
  const [note, setNote] = useState("");
  
  const submitRequestMutation = useSubmitInvestorCertificateRequest();
  const positionsQuery = useInvestorCertificatePositionsAllFunds();
  
  // Create fund options from positions data and compute default fund
  const { fundOptions, defaultFundId } = useMemo(() => {
    if (!positionsQuery.data || positionsQuery.data.length === 0) {
      const options = [{ value: "default-fund", label: t("defaultFund") }];
      return { fundOptions: options, defaultFundId: "default-fund" };
    }
    
    const options = positionsQuery.data.map(position => ({
      value: position.fundId,
      label: `${position.fundId} (${position.unitsBalance.toLocaleString("en-US")} ${t("unitsLabel")})`
    }));
    
    return { 
      fundOptions: options, 
      defaultFundId: positionsQuery.data[0].fundId 
    };
  }, [positionsQuery.data, t]);

  const handleNextStep = () => {
    if (step === 1 && (!units || !amount)) {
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
    if (!units || !amount) {
      alert(t("pleaseFillRequired"));
      return;
    }
    
    const effectiveFundIdToUse = fundId === "default-fund" ? defaultFundId : fundId;
    
    submitRequestMutation.mutate({
      type: requestType,
      fundId: effectiveFundIdToUse,
      units: Number(units),
      amount: Number(amount),
      currency: "VND",
      referenceId: referenceId.trim() || undefined,
      note: note.trim() || undefined,
      idempotencyKey: crypto.randomUUID(),
    });
  };
  
  return (
    <section className="space-y-8">
      {/* Header */}
      <div className="flex flex-col gap-2">
        <div className="flex items-center gap-3">
          <Link
            href={"/certificates" as Route}
            className="p-2 rounded-lg border border-[var(--mg-border)] hover:border-[var(--mg-border-strong)] transition-colors"
          >
            <ArrowLeft className="w-4 h-4" />
          </Link>
          <div>
            <h2 className="mg-heading-lg tracking-tight">{t("newInvestment")}</h2>
            <p className="text-sm text-[var(--mg-text-secondary)] mt-1">{t("requestSubtitle")}</p>
          </div>
        </div>
      </div>

      {/* Progress Steps */}
      <div className="mg-card">
        <div className="flex items-center justify-between mb-8">
          <div className={`flex items-center gap-3 ${step >= 1 ? "text-[var(--mg-text-primary)]" : "text-[var(--mg-text-muted)]"}`}>
            <div className={`w-8 h-8 rounded-full flex items-center justify-center ${
              step >= 1 ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)]" : "bg-[var(--mg-border-ghost)]"
            }`}>
              1
            </div>
            <span className="text-sm font-medium">{t("step1")}</span>
          </div>
          <div className={`h-1 flex-1 mx-4 ${
            step >= 2 ? "bg-[var(--mg-accent-start)]" : "bg-[var(--mg-border-ghost)]"
          }`} />
          <div className={`flex items-center gap-3 ${step >= 2 ? "text-[var(--mg-text-primary)]" : "text-[var(--mg-text-muted)]"}`}>
            <div className={`w-8 h-8 rounded-full flex items-center justify-center ${
              step >= 2 ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)]" : "bg-[var(--mg-border-ghost)]"
            }`}>
              2
            </div>
            <span className="text-sm font-medium">{t("step2")}</span>
          </div>
          <div className={`h-1 flex-1 mx-4 ${
            step >= 3 ? "bg-[var(--mg-accent-start)]" : "bg-[var(--mg-border-ghost)]"
          }`} />
          <div className={`flex items-center gap-3 ${step >= 3 ? "text-[var(--mg-text-primary)]" : "text-[var(--mg-text-muted)]"}`}>
            <div className={`w-8 h-8 rounded-full flex items-center justify-center ${
              step >= 3 ? "bg-[var(--mg-accent-start)] text-[var(--mg-text-primary)]" : "bg-[var(--mg-border-ghost)]"
            }`}>
              3
            </div>
            <span className="text-sm font-medium">{t("step3")}</span>
          </div>
        </div>

        {/* Step 1: Request Details */}
        {step === 1 && (
          <div className="space-y-6">
            <h3 className="mg-heading">{t("requestDetails")}</h3>
            <div className="grid gap-4 md:grid-cols-2">
              <div>
                <label className="block text-sm text-[var(--mg-text-secondary)] mb-2">
                  {t("requestType")} *
                </label>
                <select
                  value={requestType}
                  onChange={(e) => setRequestType(e.target.value as CertificateMovementType)}
                  className="w-full h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                >
                  <option value="Issuance">{t("issuance")}</option>
                  <option value="Redemption">{t("redemption")}</option>
                </select>
              </div>
              <div>
                <label className="block text-sm text-[var(--mg-text-secondary)] mb-2">
                  {t("fund")} *
                </label>
                <Select
                  value={fundId}
                  onChange={setFundId}
                  options={fundOptions}
                  className="w-full"
                  size="large"
                  placeholder={t("selectFundPlaceholder")}
                  loading={positionsQuery.isLoading}
                  disabled={positionsQuery.isLoading}
                  style={{
                    background: 'rgba(0, 0, 0, 0.2)',
                    borderColor: 'rgba(255, 255, 255, 0.1)',
                  }}
                  dropdownStyle={{
                    background: '#1a1a1a',
                    borderColor: 'rgba(255, 255, 255, 0.1)',
                  }}
                />
                {positionsQuery.isLoading && (
                  <p className="text-xs text-[var(--mg-text-muted)] mt-1">{t("loadingAvailableFunds")}</p>
                )}
                {positionsQuery.error && (
                  <p className="text-xs text-rose-400 mt-1">{t("failedToLoadFunds")}</p>
                )}
              </div>
              <div>
                <label className="block text-sm text-[var(--mg-text-secondary)] mb-2">
                  {t("units")} *
                </label>
                <input
                  value={units}
                  onChange={(e) => setUnits(e.target.value)}
                  type="number"
                  min="0"
                  step="0.000001"
                  className="w-full h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                  placeholder="100"
                />
              </div>
              <div>
                <label className="block text-sm text-[var(--mg-text-secondary)] mb-2">
                  {t("amount")} (VND) *
                </label>
                <input
                  value={amount}
                  onChange={(e) => setAmount(e.target.value)}
                  type="number"
                  min="0"
                  step="1"
                  className="w-full h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                  placeholder="1000000"
                />
              </div>
              <div className="md:col-span-2">
                <label className="block text-sm text-[var(--mg-text-secondary)] mb-2">
                  {t("referenceId")}
                </label>
                <input
                  value={referenceId}
                  onChange={(e) => setReferenceId(e.target.value)}
                  className="w-full h-10 rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 text-sm text-[var(--mg-text-primary)]"
                  placeholder={t("optional")}
                />
              </div>
              <div className="md:col-span-2">
                <label className="block text-sm text-[var(--mg-text-secondary)] mb-2">
                  {t("note")}
                </label>
                <textarea
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                  rows={3}
                  className="w-full rounded-lg border border-[var(--mg-border)] bg-[var(--mg-bg-subtle)] px-3 py-2 text-sm text-[var(--mg-text-primary)] resize-none"
                  placeholder={t("optional")}
                />
              </div>
            </div>
            <div className="flex justify-end">
              <button
                onClick={handleNextStep}
                className="mg-btn-primary py-2.5 px-6 text-sm"
              >
                {t("next")}
              </button>
            </div>
          </div>
        )}

        {/* Step 2: Review & Confirm */}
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
                  <span className="text-sm text-[var(--mg-text-secondary)]">{t("units")}:</span>
                  <span className="text-sm font-semibold text-[var(--mg-text-primary)]">
                    {units ? Number(units).toLocaleString("en-US") : "0"}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-sm text-[var(--mg-text-secondary)]">{t("amount")}:</span>
                  <span className="text-sm font-semibold text-[var(--mg-text-primary)]">
                    {amount ? new Intl.NumberFormat("vi-VN", {
                      style: "currency",
                      currency: "VND",
                    }).format(Number(amount)) : "0 VND"}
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
                    <span className="text-sm font-semibold text-[var(--mg-text-primary)] text-right max-w-xs">{note}</span>
                  </div>
                )}
              </div>
            </div>
            <div className="flex items-center gap-3 p-4 rounded-lg border border-amber-500/20 bg-amber-500/10">
              <CheckCircle className="w-5 h-5 text-amber-400" />
              <p className="text-sm text-amber-300">{t("reviewWarning")}</p>
            </div>
            <div className="flex justify-between">
              <button
                onClick={handlePreviousStep}
                className="mg-btn-secondary py-2.5 px-6 text-sm"
              >
                {t("back")}
              </button>
              <button
                onClick={handleNextStep}
                className="mg-btn-primary py-2.5 px-6 text-sm"
              >
                {t("confirm")}
              </button>
            </div>
          </div>
        )}

        {/* Step 3: Submission */}
        {step === 3 && (
          <div className="space-y-6">
            <h3 className="mg-heading">{t("submission")}</h3>
            {submitRequestMutation.isPending ? (
              <div className="py-12 text-center">
                <div className="inline-block animate-spin rounded-full h-12 w-12 border-4 border-[var(--mg-accent-start)] border-t-transparent"></div>
                <p className="mt-4 text-sm text-[var(--mg-text-secondary)]">{t("submitting")}</p>
              </div>
            ) : submitRequestMutation.isSuccess ? (
              <div className="py-12 text-center">
                <div className="inline-flex items-center justify-center w-16 h-16 rounded-full bg-emerald-500/20 mb-4">
                  <CheckCircle className="w-8 h-8 text-emerald-400" />
                </div>
                <h4 className="mg-heading mb-2">{t("successTitle")}</h4>
                <p className="text-sm text-[var(--mg-text-secondary)] mb-6">
                  {t("successMessage")}
                </p>
                <div className="flex flex-col sm:flex-row gap-3 justify-center">
                  <Link
                    href={"/certificates" as Route}
                    className="mg-btn-secondary py-2.5 px-6 text-sm"
                  >
                    {t("backToDashboard")}
                  </Link>
                  <button
                    onClick={() => {
                      setStep(1);
                      setUnits("");
                      setAmount("");
                      setReferenceId("");
                      setNote("");
                    }}
                    className="mg-btn-primary py-2.5 px-6 text-sm"
                  >
                    {t("newRequest")}
                  </button>
                </div>
              </div>
            ) : submitRequestMutation.isError ? (
              <div className="py-12 text-center">
                <div className="inline-flex items-center justify-center w-16 h-16 rounded-full bg-rose-500/20 mb-4">
                  <FileText className="w-8 h-8 text-rose-400" />
                </div>
                <h4 className="mg-heading mb-2">{t("errorTitle")}</h4>
                <p className="text-sm text-[var(--mg-text-secondary)] mb-6">
                  {t("errorMessage")}
                </p>
                <div className="flex flex-col sm:flex-row gap-3 justify-center">
                  <button
                    onClick={handlePreviousStep}
                    className="mg-btn-secondary py-2.5 px-6 text-sm"
                  >
                    {t("back")}
                  </button>
                  <button
                    onClick={handleSubmit}
                    className="mg-btn-primary py-2.5 px-6 text-sm"
                  >
                    {t("tryAgain")}
                  </button>
                </div>
              </div>
            ) : (
              <div className="py-12 text-center">
                <div className="inline-flex items-center justify-center w-16 h-16 rounded-full bg-blue-500/20 mb-4">
                  <CirclePlus className="w-8 h-8 text-blue-400" />
                </div>
                <h4 className="mg-heading mb-2">{t("readyToSubmit")}</h4>
                <p className="text-sm text-[var(--mg-text-secondary)] mb-6">
                  {t("submitDescription")}
                </p>
                <div className="flex flex-col sm:flex-row gap-3 justify-center">
                  <button
                    onClick={handlePreviousStep}
                    className="mg-btn-secondary py-2.5 px-6 text-sm"
                  >
                    {t("back")}
                  </button>
                  <button
                    onClick={handleSubmit}
                    className="mg-btn-primary py-2.5 px-6 text-sm"
                  >
                    {t("submitRequest")}
                  </button>
                </div>
              </div>
            )}
          </div>
        )}
      </div>

      {/* Help Section */}
      <div className="mg-card">
        <h3 className="text-sm font-semibold text-[var(--mg-text-primary)] mb-4">{t("needHelp")}</h3>
        <div className="grid gap-4 md:grid-cols-3">
          <div className="p-4 rounded-lg border border-[var(--mg-border)]">
            <Briefcase className="w-5 h-5 text-[var(--mg-accent-start)] mb-2" />
            <p className="text-sm font-medium text-[var(--mg-text-primary)] mb-1">{t("help1Title")}</p>
            <p className="text-xs text-[var(--mg-text-secondary)]">{t("help1Desc")}</p>
          </div>
          <div className="p-4 rounded-lg border border-[var(--mg-border)]">
            <FileText className="w-5 h-5 text-[var(--mg-accent-start)] mb-2" />
            <p className="text-sm font-medium text-[var(--mg-text-primary)] mb-1">{t("help2Title")}</p>
            <p className="text-xs text-[var(--mg-text-secondary)]">{t("help2Desc")}</p>
          </div>
          <div className="p-4 rounded-lg border border-[var(--mg-border)]">
            <CheckCircle className="w-5 h-5 text-[var(--mg-accent-start)] mb-2" />
            <p className="text-sm font-medium text-[var(--mg-text-primary)] mb-1">{t("help3Title")}</p>
            <p className="text-xs text-[var(--mg-text-secondary)]">{t("help3Desc")}</p>
          </div>
        </div>
      </div>
    </section>
  );
}