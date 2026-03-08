"use client";

import { Sparkles } from "lucide-react";

type AiLabelProps = {
  className?: string;
};

export function AiLabel({ className }: AiLabelProps) {
  return (
    <span
      className={`inline-flex items-center gap-1 rounded-full bg-indigo-500/10 border border-indigo-500/20 px-2.5 py-0.5 text-[9px] font-black uppercase tracking-[0.1em] text-indigo-300 shadow-[0_0_12px_rgba(99,102,241,0.15)] ${
        className ?? ""
      }`}
      title="AI-assisted content. Verify against official data and policies before making decisions."
    >
      <Sparkles className="w-2.5 h-2.5" />
      AI-assisted
    </span>
  );
}
