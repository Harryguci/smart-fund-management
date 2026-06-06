import { NextRequest, NextResponse } from "next/server";
import { getServerEnv } from "@/lib/env/server";

const HOP_BY_HOP_HEADERS = new Set([
  "connection",
  "keep-alive",
  "proxy-authenticate",
  "proxy-authorization",
  "te",
  "trailer",
  "transfer-encoding",
  "upgrade",
]);

async function proxy(request: NextRequest, method: string) {
  const env = getServerEnv();
  const baseUrl = (env.INTERNAL_AUTH_AUTHORITY || env.NEXT_PUBLIC_AUTH_AUTHORITY).replace(/\/$/, "");
  const upstreamUrl = new URL(request.nextUrl.pathname.replace(/^\/auth-proxy/, ""), baseUrl);
  upstreamUrl.search = request.nextUrl.search;

  const headers = new Headers(request.headers);
  headers.delete("host");
  headers.delete("content-length");
  headers.delete("accept-encoding");
  for (const header of Array.from(headers.keys())) {
    if (HOP_BY_HOP_HEADERS.has(header.toLowerCase())) {
      headers.delete(header);
    }
  }

  const init: RequestInit & { duplex?: "half" } = {
    method,
    headers,
    cache: "no-store",
  };

  if (method !== "GET" && method !== "HEAD") {
    const body = await request.arrayBuffer();
    init.body = body.byteLength > 0 ? body : undefined;
    if (init.body) {
      init.duplex = "half";
    }
  }

  const response = await fetch(upstreamUrl, init);
  const responseHeaders = new Headers(response.headers);
  responseHeaders.delete("content-encoding");
  responseHeaders.delete("content-length");
  responseHeaders.delete("transfer-encoding");

  return new NextResponse(response.body, {
    status: response.status,
    statusText: response.statusText,
    headers: responseHeaders,
  });
}

export async function GET(request: NextRequest) {
  return proxy(request, "GET");
}

export async function POST(request: NextRequest) {
  return proxy(request, "POST");
}

export async function PUT(request: NextRequest) {
  return proxy(request, "PUT");
}

export async function PATCH(request: NextRequest) {
  return proxy(request, "PATCH");
}

export async function DELETE(request: NextRequest) {
  return proxy(request, "DELETE");
}

export async function OPTIONS(request: NextRequest) {
  return proxy(request, "OPTIONS");
}
