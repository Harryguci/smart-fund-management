import NextAuth from "next-auth";
import { createAuthOptions } from "@sfms/auth";

const authOptions = createAuthOptions({
  authority: process.env.NEXT_PUBLIC_AUTH_AUTHORITY!,
  clientId: process.env.NEXT_PUBLIC_CLIENT_ID!,
  clientSecret: process.env.AUTH_CLIENT_SECRET || "1q2w3e*",
  secret: process.env.NEXTAUTH_SECRET!,
  signInPage: "/auth/signin",
  errorPage: "/auth/error",
});

const handler = NextAuth(authOptions);

export { handler as GET, handler as POST };
