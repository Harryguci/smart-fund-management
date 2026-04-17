import type { NextAuthOptions } from "next-auth";
import type { OAuthConfig } from "next-auth/providers/oauth";
import type { JWT } from "next-auth/jwt";
import { Agent as HttpsAgent } from "https";
import { getServerEnv } from "@/lib/env/server";

type OidcProfile = {
  sub?: string;
  name?: string;
  email?: string;
  roles?: string | string[];
  role?: string | string[];
};

async function refreshAccessToken(token: JWT): Promise<JWT> {
  try {
    const env = getServerEnv();
    if (!token.refreshToken) {
      return { ...token, error: "RefreshAccessTokenError" };
    }

    const allowSelfSignedCerts = env.AUTH_ACCEPT_SELF_SIGNED_CERTS === "true";
    
    // Prepare fetch options
    const fetchOptions: any = {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body: new URLSearchParams({
        grant_type: "refresh_token",
        refresh_token: token.refreshToken,
        client_id: env.NEXT_PUBLIC_CLIENT_ID,
        client_secret: env.AUTH_CLIENT_SECRET,
      }),
      cache: "no-store",
    };

    // Add agent only in Node.js environment
    if (typeof window === 'undefined' && allowSelfSignedCerts) {
      const { Agent: HttpsAgent } = await import('https');
      fetchOptions.agent = new HttpsAgent({ rejectUnauthorized: false });
    }

    const response = await fetch(`${env.NEXT_PUBLIC_AUTH_AUTHORITY}/connect/token`, fetchOptions);

    if (!response.ok) {
      return { ...token, error: "RefreshAccessTokenError" };
    }

    const refreshed = (await response.json()) as {
      access_token: string;
      expires_in: number;
      refresh_token?: string;
      id_token?: string;
    };

    return {
      ...token,
      accessToken: refreshed.access_token,
      accessTokenExpires: Date.now() + refreshed.expires_in * 1000,
      refreshToken: refreshed.refresh_token ?? token.refreshToken,
      idToken: refreshed.id_token ?? token.idToken,
      error: undefined,
    };
  } catch {
    return { ...token, error: "RefreshAccessTokenError" };
  }
}

export function getAuthOptions(): NextAuthOptions {
  const env = getServerEnv();
  // Always allow self-signed certificates if the environment variable is set
  const allowSelfSignedCerts = env.AUTH_ACCEPT_SELF_SIGNED_CERTS === "true";
  const insecureHttpsAgent = allowSelfSignedCerts
    ? new HttpsAgent({ rejectUnauthorized: false })
    : undefined;

  if (allowSelfSignedCerts) {
    process.env.NODE_TLS_REJECT_UNAUTHORIZED = "0";
  }

  const abpProvider: OAuthConfig<OidcProfile> = {
    id: "abp",
    name: "ABP Identity",
    type: "oauth",
    clientId: env.NEXT_PUBLIC_CLIENT_ID,
    clientSecret: env.AUTH_CLIENT_SECRET,
    checks: ["pkce", "state"],
    authorization: {
      url: `${env.NEXT_PUBLIC_AUTH_AUTHORITY}/connect/authorize`,
      params: {
        scope:
          "openid profile email phone roles offline_access SmartFundManagementSystemApplication",
      },
    },
    token: {
      url: `${env.NEXT_PUBLIC_AUTH_AUTHORITY}/connect/token`,
    },
    userinfo: {
      url: `${env.NEXT_PUBLIC_AUTH_AUTHORITY}/connect/userinfo`,
    },
    profile(profile: OidcProfile) {
      const rolesClaim = profile.roles || profile.role || [];
      const roles = Array.isArray(rolesClaim) ? rolesClaim : [rolesClaim];

      return {
        id: profile.sub ?? "",
        name: profile.name ?? "",
        email: profile.email ?? "",
        roles: roles,
      };
    },
  };

  // Add httpOptions only in Node.js environment
  if (typeof window === 'undefined' && insecureHttpsAgent) {
    abpProvider.httpOptions = {
      agent: insecureHttpsAgent,
    };
  }

  return {
    secret: env.NEXTAUTH_SECRET,
    session: { strategy: "jwt" },
    providers: [abpProvider],
    callbacks: {
      async jwt({ token, account, profile }) {
        if (account && profile) {
          console.log("DEBUG: Raw Profile from ABP:", profile);
          const profileWithId = profile as OidcProfile & Record<string, any>;
          const rolesClaim = profileWithId.roles || profileWithId.role || profileWithId["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] || [];
          const roles = Array.isArray(rolesClaim) ? rolesClaim : [rolesClaim];
          
          return {
            ...token,
            accessToken: account.access_token,
            refreshToken: account.refresh_token,
            idToken: account.id_token,
            accessTokenExpires: (account.expires_at ?? 0) * 1000,
            user: {
              id: profileWithId.sub,
              name: profileWithId.name,
              email: profileWithId.email,
              roles: roles,
            },
          };
        }

        if (token.accessTokenExpires && Date.now() < token.accessTokenExpires) {
          return token;
        }

        return refreshAccessToken(token);
      },
      async session({ session, token }) {
        try {
          const safeSession = session ?? { expires: new Date().toISOString(), user: {} };
          return {
            ...safeSession,
            accessToken: token.accessToken,
            idToken: token.idToken,
            error: token.error,
            user: {
              ...safeSession.user,
              id: token.user?.id,
              roles: token.user?.roles ?? [],
            },
          };
        } catch {
          return {
            expires: session?.expires ?? new Date().toISOString(),
            user: {
              name: session?.user?.name ?? null,
              email: session?.user?.email ?? null,
              image: session?.user?.image ?? null,
            },
          };
        }
      },
      async redirect({ url, baseUrl }) {
        if (url.startsWith(baseUrl)) {
          return url;
        }
        if (url.startsWith("/")) {
          return `${baseUrl}${url}`;
        }
        return baseUrl;
      },
    },
    pages: {
      signIn: "/auth/signin",
      error: "/auth/error",
    },
  };
}
