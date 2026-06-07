import { NextRequest, NextResponse } from "next/server";
import { getApiBaseUrl } from "@/lib/api/base-url";

const DOCX_REQUEST_TIMEOUT_MS = 30 * 60 * 1000;

export async function GET(
  request: NextRequest,
  context: { params: Promise<{ symbol: string }> },
) {
  const { symbol } = await context.params;
  const apiBaseUrl = getApiBaseUrl();
  const authorization = request.headers.get("authorization");

  if (!authorization) {
    return NextResponse.json(
      { error: "Missing authorization header" },
      { status: 401 },
    );
  }

  const correlationId =
    globalThis.crypto?.randomUUID?.() ?? `cid-${Date.now()}`;
  const upstreamUrl =
    `${apiBaseUrl}/api/predictive/api/v1/analysis/` +
    `${encodeURIComponent(symbol)}?format=docx`;

  const upstreamResponse = await fetch(upstreamUrl, {
    method: "GET",
      headers: {
        Authorization: authorization,
        "X-Correlation-Id": correlationId,
        ...(apiBaseUrl.includes("ngrok")
          ? { "ngrok-skip-browser-warning": "true" }
          : {}),
      },
    signal: AbortSignal.timeout(DOCX_REQUEST_TIMEOUT_MS),
    cache: "no-store",
  });

  if (!upstreamResponse.ok) {
    const message = await upstreamResponse.text().catch(() => "");
    return NextResponse.json(
      { error: message || "Failed to download analysis report" },
      { status: upstreamResponse.status },
    );
  }

  const headers = new Headers();
  const contentType = upstreamResponse.headers.get("content-type");
  const contentDisposition = upstreamResponse.headers.get("content-disposition");

  if (contentType) {
    headers.set("content-type", contentType);
  }
  if (contentDisposition) {
    headers.set("content-disposition", contentDisposition);
  }

  return new NextResponse(upstreamResponse.body, {
    status: upstreamResponse.status,
    headers,
  });
}
