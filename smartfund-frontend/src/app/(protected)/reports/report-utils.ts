"use client";

import type { ManagedReportDetail } from "@/lib/api/managed-reports-types";

export function toDisplayDate(value?: string | null) {
  if (!value) return "N/A";
  return new Date(value).toLocaleDateString("en-GB", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
}

export function formatFileSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export function packageFileName(report: ManagedReportDetail) {
  const safeTitle = report.title.replace(/[^\w\-]+/g, "_");
  return `${safeTitle || "report"}_package.zip`;
}
