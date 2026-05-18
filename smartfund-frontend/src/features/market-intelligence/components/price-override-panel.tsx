"use client";

import * as React from "react";
import { useSession } from "next-auth/react";
import { ApiError } from "@/lib/api/errors";
import { MoneyInput } from "@/components/money-input";
import { upsertPriceOverride } from "@/lib/api/market-data";

export function PriceOverridePanel() {
  const { data: session } = useSession();
  const accessToken = session?.accessToken as string | undefined;
  const [ticker, setTicker] = React.useState("");
  const [price, setPrice] = React.useState("");
  const [reason, setReason] = React.useState("");
  const [busy, setBusy] = React.useState(false);
  const [message, setMessage] = React.useState<string | null>(null);
  const [error, setError] = React.useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setMessage(null);
    setError(null);
    if (!accessToken) {
      setError("Sign in required.");
      return;
    }
    const sym = ticker.trim().toUpperCase();
    const p = Number.parseFloat(price);
    if (!sym) {
      setError("Instrument ticker is required.");
      return;
    }
    if (!Number.isFinite(p)) {
      setError("Override price must be a number.");
      return;
    }
    setBusy(true);
    try {
      await upsertPriceOverride(
        { symbol: sym, overridePrice: p, reason: reason.trim() || undefined },
        accessToken,
      );
      setMessage(`Override applied for ${sym}.`);
      setTicker("");
      setPrice("");
      setReason("");
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message);
      } else {
        setError("Request failed.");
      }
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="rounded-xl bg-[var(--mg-bg-elevated)] border border-[var(--mg-border)] p-5 space-y-4 shadow-inner">
      <div className="flex items-center gap-2">
        <span className="text-[10px] font-bold uppercase tracking-[0.15em] text-emerald-700 dark:text-emerald-300/90">
          Internal price override
        </span>
      </div>
      <form onSubmit={handleSubmit} className="space-y-3">
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <label className="space-y-1 block">
            <span className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">Instrument ticker</span>
            <input
              value={ticker}
              onChange={(e) => setTicker(e.target.value)}
              placeholder="e.g. BTC/USD"
              className="w-full rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] px-3 py-2 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:outline-none focus:ring-1 focus:ring-emerald-500/50"
            />
          </label>
          <label className="space-y-1 block">
            <span className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">Override price</span>
            <MoneyInput
              value={price}
              onChange={setPrice}
              placeholder="0.0000"
              className="w-full rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] px-3 py-2 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:outline-none focus:ring-1 focus:ring-emerald-500/50"
            />
          </label>
        </div>
        <label className="space-y-1 block">
          <span className="text-[9px] font-bold text-[var(--mg-text-muted)] uppercase tracking-wider">Reason (optional)</span>
          <input
            value={reason}
            onChange={(e) => setReason(e.target.value)}
            placeholder="Desk note / ticket"
            className="w-full rounded-md bg-[var(--mg-bg-subtle)] border border-[var(--mg-border)] px-3 py-2 text-sm text-[var(--mg-text-primary)] placeholder:text-[var(--mg-text-muted)] focus:outline-none focus:ring-1 focus:ring-emerald-500/50"
          />
        </label>
        <button
          type="submit"
          disabled={busy}
          className="w-full sm:w-auto px-5 py-2 rounded-md bg-emerald-500/90 hover:bg-emerald-400 text-black text-xs font-bold uppercase tracking-wider disabled:opacity-50"
        >
          {busy ? "Submitting…" : "Submit adjustments"}
        </button>
      </form>
      {message && <p className="text-xs text-emerald-700 dark:text-emerald-300">{message}</p>}
      {error && <p className="text-xs text-rose-400">{error}</p>}
      <p className="text-[10px] leading-relaxed text-[var(--mg-text-muted)]">
        Manual adjustments bypass external quote APIs for display, emit audit events, and are limited to a small deviation
        from the last stored quote unless policy is changed server-side.
      </p>
    </div>
  );
}
