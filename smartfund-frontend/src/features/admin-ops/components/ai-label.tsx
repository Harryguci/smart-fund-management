"use client";

type AiLabelProps = {
  className?: string;
};

export function AiLabel({ className }: AiLabelProps) {
  return (
    <span
      className={`inline-flex items-center rounded-full bg-slate-100 px-2 py-0.5 text-[10px] font-medium uppercase tracking-wide text-slate-600 ${
        className ?? ""
      }`}
      title="AI-assisted content. Verify against official data and policies before making decisions."
    >
      AI-assisted
    </span>
  );
}

