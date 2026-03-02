import NextAuth from "next-auth";
import { getAuthOptions } from "@/lib/auth/options";

export const dynamic = "force-dynamic";

function getAuthHandler() {
  return NextAuth(getAuthOptions());
}

export async function GET(request: Request, context: unknown) {
  return getAuthHandler()(request, context);
}

export async function POST(request: Request, context: unknown) {
  return getAuthHandler()(request, context);
}
