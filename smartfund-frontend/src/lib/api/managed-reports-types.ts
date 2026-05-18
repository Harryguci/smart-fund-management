export type ManagedReportAttachment = {
  id: string;
  fileName: string;
  contentType: string;
  extension: string;
  fileSize: number;
  canPreview: boolean;
  previewKind?: "pdf" | "html" | null;
  createdAtUtc: string;
};

export type ManagedReportSummary = {
  id: string;
  title: string;
  summary?: string | null;
  createdBy: string;
  createdAtUtc: string;
  attachmentCount: number;
  previewableAttachmentCount: number;
};

export type ManagedReportDetail = ManagedReportSummary & {
  attachments: ManagedReportAttachment[];
};

export type ManagedReportsListResponse = {
  items: ManagedReportSummary[];
  total: number;
  page: number;
  pageSize: number;
};
