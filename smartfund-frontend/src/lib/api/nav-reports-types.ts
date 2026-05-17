export type NavReportArtifactFormat = "pdf" | "html" | "xlsx";

export type NavReportArtifact = {
  format: NavReportArtifactFormat;
  contentType: string;
  hasPreview: boolean;
};

export type NavReportSpreadsheetPreview = {
  sheetName: string;
  columns: string[];
  rows: string[][];
};

export type NavReportSummary = {
  id: string;
  fundId: string;
  fundName: string;
  valuationDate: string;
  fromDate?: string | null;
  toDate?: string | null;
  format: string;
  status: "Draft" | "Published";
  title?: string | null;
  createdBy: string;
  createdAtUtc: string;
  publishedAtUtc?: string | null;
  publishedBy?: string | null;
  availableFormats: NavReportArtifactFormat[];
  isLegacySingleFormat: boolean;
};

export type NavReportDetail = NavReportSummary & {
  artifacts: NavReportArtifact[];
};

export type NavReportsListResponse = {
  items: NavReportSummary[];
  total: number;
  page: number;
  pageSize: number;
};

export type NavReportPreviewResponse =
  | { kind: "blob"; blob: Blob }
  | { kind: "spreadsheet"; preview: NavReportSpreadsheetPreview };
