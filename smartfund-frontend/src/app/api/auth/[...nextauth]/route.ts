import NextAuth from "next-auth";
import { getAuthOptions } from "@/lib/auth/options";

export const dynamic = "force-dynamic";

// Single handler, created on first use so container env is loaded before options are read.
let handler: ReturnType<typeof NextAuth> | undefined;

function authHandler() {
  if (!handler) {
    handler = NextAuth(getAuthOptions());
  }
  return handler;
}

export const GET = (req: Request, ctx: unknown) => authHandler()(req, ctx);
export const POST = (req: Request, ctx: unknown) => authHandler()(req, ctx);
