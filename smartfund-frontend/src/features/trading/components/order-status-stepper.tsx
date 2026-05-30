"use client";

import * as React from "react";
import { useTranslations } from "next-intl";
import { Check } from "lucide-react";
import type { TradingOrderStatus } from "@/lib/api/admin/types";
import {
  getActiveStep,
  isTerminalStatus,
  WORKFLOW_STEPS,
  type WorkflowStep,
} from "@/features/trading/lib/order-workflow";
import { orderStatusLabel, workflowStepLabel } from "@/features/trading/lib/order-labels";

export function OrderStatusStepper({
  status,
}: {
  status: TradingOrderStatus;
}) {
  const t = useTranslations("AdminOrders");
  const activeStep = getActiveStep(status);
  const terminal = isTerminalStatus(status);

  return (
    <div className="w-full">
      <div className="flex items-center justify-between gap-1">
        {WORKFLOW_STEPS.map((step, index) => {
          const isComplete = step < activeStep;
          const isActive = step === activeStep && !terminal;
          const isFailed =
            terminal && step === activeStep && status === "Rejected";
          const isCancelled =
            terminal && step === activeStep && status === "Cancelled";

          return (
            <React.Fragment key={step}>
              <StepCircle
                step={step}
                label={workflowStepLabel(t, step)}
                isComplete={isComplete}
                isActive={isActive}
                isFailed={isFailed}
                isCancelled={isCancelled}
              />
              {index < WORKFLOW_STEPS.length - 1 && (
                <div
                  className={`flex-1 h-0.5 min-w-[12px] rounded-full transition-colors ${
                    isComplete
                      ? "bg-[var(--mg-accent-start)]"
                      : "bg-[var(--mg-border)]"
                  }`}
                />
              )}
            </React.Fragment>
          );
        })}
      </div>
      {terminal && (
        <div className="mt-3 flex justify-center">
          <span
            className={`mg-badge text-[10px] ${
              status === "Rejected"
                ? "bg-rose-500/10 text-rose-400 border border-rose-500/20"
                : "bg-[var(--mg-bg-subtle)] text-[var(--mg-text-muted)] border border-[var(--mg-border)]"
            }`}
          >
            {orderStatusLabel(t, status)}
          </span>
        </div>
      )}
    </div>
  );
}

function StepCircle({
  step,
  label,
  isComplete,
  isActive,
  isFailed,
  isCancelled,
}: {
  step: WorkflowStep;
  label: string;
  isComplete: boolean;
  isActive: boolean;
  isFailed: boolean;
  isCancelled: boolean;
}) {
  const circleClass = isFailed
    ? "bg-rose-500/20 border-rose-400 text-rose-400"
    : isCancelled
      ? "bg-[var(--mg-bg-subtle)] border-[var(--mg-text-muted)] text-[var(--mg-text-muted)]"
      : isComplete
        ? "bg-[var(--mg-accent-start)] border-[var(--mg-accent-start)] text-white"
        : isActive
          ? "bg-[var(--mg-accent-start)]/20 border-[var(--mg-accent-start)] text-[var(--mg-accent-start)]"
          : "bg-[var(--mg-bg-subtle)] border-[var(--mg-border)] text-[var(--mg-text-muted)]";

  return (
    <div className="flex flex-col items-center gap-1.5 min-w-0 flex-shrink-0">
      <div
        className={`w-8 h-8 rounded-full border-2 flex items-center justify-center text-xs font-bold transition-all ${circleClass}`}
      >
        {isComplete ? <Check className="w-4 h-4" /> : step}
      </div>
      <span
        className={`text-[9px] font-bold uppercase tracking-wider text-center max-w-[72px] leading-tight ${
          isActive || isComplete
            ? "text-[var(--mg-text-primary)]"
            : "text-[var(--mg-text-muted)]"
        }`}
      >
        {label}
      </span>
    </div>
  );
}
