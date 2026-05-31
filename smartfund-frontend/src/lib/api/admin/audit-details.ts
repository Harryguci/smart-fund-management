export type AuditDetailsView = {
  fields: Record<string, unknown>;
  rawText?: string;
  sourceService?: string;
  correlationId?: string;
};

export function parseAuditDetails(details?: string | null): AuditDetailsView | null {
  if (!details) {
    return null;
  }

  try {
    const parsed = JSON.parse(details) as unknown;
    if (!parsed || typeof parsed !== "object" || Array.isArray(parsed)) {
      return { fields: {}, rawText: details };
    }

    const fields = { ...(parsed as Record<string, unknown>) };
    const sourceService =
      typeof fields.sourceService === "string" ? fields.sourceService : undefined;
    const correlationId =
      typeof fields.correlationId === "string" ? fields.correlationId : undefined;

    return {
      fields,
      sourceService,
      correlationId,
    };
  } catch {
    return { fields: {}, rawText: details };
  }
}
