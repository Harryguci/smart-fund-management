/**
 * Shared export/download utilities for report blobs.
 */

export async function downloadBlob(
  blob: Blob,
  filename: string,
): Promise<void> {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  a.remove();
  URL.revokeObjectURL(url);
}

export function reportFilename(
  reportType: string,
  fundId: string,
  format: string,
  date?: string,
): string {
  const d = date ?? new Date().toISOString().split("T")[0];
  return `SmartFund_${reportType}_${fundId}_${d}.${format}`;
}

export type ExportFormat = "pdf" | "xlsx" | "csv" | "html";
