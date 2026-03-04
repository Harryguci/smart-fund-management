# SFMS Frontend Core

Single-app Next.js App Router foundation for SFMS with OIDC auth (NextAuth), protected route groups, and a typed API/query layer.

## Requirements

- Node.js 22+
- pnpm 10+
- Running IdentityService and API Gateway

## Setup

1. Copy `.env.example` to `.env.local`.
2. Fill real values for OIDC and API URLs.
3. Install dependencies:

```bash
pnpm install
```

4. Start development server:

```bash
pnpm dev
```

5. Open `http://localhost:3000`.

## Scripts

- `pnpm dev` - run development server
- `pnpm lint` - lint code
- `pnpm type-check` - run TypeScript checks
- `pnpm test` - run unit tests with coverage
- `pnpm build` - build production bundle
- `pnpm start` - run production server

## Core Routes

- `/auth/signin` - user sign-in page
- `/auth/signout` - OIDC sign-out orchestration
- `/dashboard` - protected home
- `/profile` - protected placeholder
- `/ekyc` - protected placeholder
- `/balances` - protected placeholder
- `/sentiment` - protected sentiment page (ticker sentiment + history)

## Sentiment Integration (AIIntelligence)

- Uses **SentimentAnalysisService** behind the main API gateway (`NEXT_PUBLIC_API_URL`).
- Client code lives in:
  - `src/lib/api/sentiment.ts` - typed API wrapper over `/api/sentiment/v1/sentiment/*`.
  - `src/features/sentiment/queries/*` - React Query hooks using NextAuth access tokens.
  - `src/features/sentiment/components/*` - sentiment card and history chart.
- To try it locally:
  1. Start SentimentAnalysisService on the backend and configure YARP to route `/api/sentiment/v1/*`.
  2. Set `NEXT_PUBLIC_API_URL` in `.env.local` to the gateway base URL.
  3. Sign in, then navigate to `/sentiment` and query a ticker (e.g. `AAPL`).

## Troubleshooting

- Redirect loops after login:
  - verify `NEXTAUTH_URL`, `NEXTAUTH_SECRET`, authority and client values
  - clear browser cookies and session storage for localhost
  - confirm `/api/auth/session` returns valid session payload
- OAuth sign-in failure:
  - check IdentityService is running and reachable
  - confirm registered callback URI: `http://localhost:3000/api/auth/callback/abp`
  - for local self-signed certs, set `AUTH_ACCEPT_SELF_SIGNED_CERTS=true` in `.env.local`
- 401 from API:
  - verify gateway audience config and token scopes
  - verify access token is attached in authenticated API requests

## Docker Local Run

```bash
docker compose -f docker-compose.frontend.yml up --build
```
