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
  console.warn("DEBUG: Refresh flow disabled because refresh tokens are no longer stored in the session JWT");
  return { ...token, error: "RefreshAccessTokenError" };
}

async function tracedJsonFetch(
  label: string,
  url: string,
  init: RequestInit,
): Promise<Response> {
  console.info(`DEBUG: ${label} -> ${url}`);

  try {
    const response = await fetch(url, init);
    console.info(`DEBUG: ${label} <- ${response.status} ${response.statusText}`);
    return response;
  } catch (error) {
    console.error(`DEBUG: ${label} fetch failed for ${url}:`, error);
    throw error;
  }
}

export function getAuthOptions(): NextAuthOptions {
  const env = getServerEnv();
  const allowSelfSignedCerts = env.AUTH_ACCEPT_SELF_SIGNED_CERTS === "true";
  
  if (allowSelfSignedCerts) {
    process.env.NODE_TLS_REJECT_UNAUTHORIZED = "0";
  }

  const publicAuthority = env.NEXT_PUBLIC_AUTH_AUTHORITY.replace(/\/$/, "");
  const internalAuthority = (env.INTERNAL_AUTH_AUTHORITY || publicAuthority).replace(/\/$/, "");
  
  const isHttps = publicAuthority.startsWith("https") || internalAuthority.startsWith("https");
  const insecureHttpsAgent = (allowSelfSignedCerts && isHttps)
    ? new HttpsAgent({ rejectUnauthorized: false })
    : undefined;
  
  const abpProvider: OAuthConfig<OidcProfile> = {
    id: "abp",
    name: "ABP Identity",
    type: "oauth",
    clientId: env.NEXT_PUBLIC_CLIENT_ID,
    clientSecret: env.AUTH_CLIENT_SECRET,
    checks: ["pkce", "state"],
    // Issuer metadata for openid-client (no wellKnown — avoids server-side discovery hairpin).
    issuer: `${publicAuthority}/`,
    jwks_endpoint: `${publicAuthority}/.well-known/jwks`,
    authorization: {
      url: `${publicAuthority}/connect/authorize`,
      params: {
        scope: "openid profile email phone roles offline_access SmartFundManagementSystemApplication",
      },
    },
    token: {
      url: `${internalAuthority}/connect/token`,
      async request(context) {
        console.info("DEBUG: token.request start", {
          internalAuthority,
          hasCode: Boolean(context.params.code),
          hasVerifier: Boolean(context.checks.code_verifier),
          redirectUri: context.provider.callbackUrl,
        });

        const params = new URLSearchParams({
          grant_type: "authorization_code",
          code: context.params.code!,
          redirect_uri: context.provider.callbackUrl!,
          client_id: context.provider.clientId!,
          client_secret: context.provider.clientSecret!,
        });

        if (context.checks.code_verifier) {
          params.append("code_verifier", context.checks.code_verifier);
        }

        const response = await tracedJsonFetch("token.request", `${internalAuthority}/connect/token`, {
          method: "POST",
          headers: { "Content-Type": "application/x-www-form-urlencoded" },
          body: params,
        });

        if (!response.ok) {
          const body = await response.text();
          throw new Error(`Token request failed: ${response.status} ${body}`);
        }

        return { tokens: await response.json() };
      },
    },
    userinfo: {
      url: `${internalAuthority}/connect/userinfo`,
      async request(context) {
        console.info("DEBUG: userinfo.request start", {
          internalAuthority,
          hasAccessToken: Boolean(context.tokens.access_token),
        });

        const response = await tracedJsonFetch("userinfo.request", `${internalAuthority}/connect/userinfo`, {
          headers: {
            Authorization: `Bearer ${context.tokens.access_token}`,
          },
        });

        if (!response.ok) {
          const body = await response.text();
          throw new Error(`Userinfo request failed: ${response.status} ${body}`);
        }

        return await response.json();
      },
    },
    client: {
      token_endpoint_auth_method: "client_secret_post",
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
    debug: process.env.NEXTAUTH_DEBUG === "true",
    session: { strategy: "jwt" },
    providers: [abpProvider],
    logger: {
      error(code, metadata) {
        console.error("DEBUG: next-auth error", code, metadata);
      },
      warn(code) {
        console.warn("DEBUG: next-auth warn", code);
      },
      debug(code, metadata) {
        console.debug("DEBUG: next-auth debug", code, metadata);
      },
    },
    callbacks: {
      async jwt({ token, account, profile }) {
        if (account && profile) {
          console.log("DEBUG: Initial sign-in. Account:", { 
            type: account.type, 
            provider: account.provider,
            expires_at: account.expires_at 
          });
          console.log("DEBUG: Raw Profile from ABP:", profile);
          
          const profileWithId = profile as OidcProfile & Record<string, any>;
          const rolesClaim = profileWithId.roles || profileWithId.role || profileWithId["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] || [];
          const roles = Array.isArray(rolesClaim) ? rolesClaim : [rolesClaim];
          
          return {
            ...token,
            accessToken: account.access_token,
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
        // Block accidental redirects to Docker-only hostnames (from stale OIDC metadata).
        if (/sfms-api-gateway|127\.0\.0\.1:8080/i.test(url)) {
          return `${baseUrl}/auth/signin?error=Configuration`;
        }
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
