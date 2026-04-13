# SFMS Frontend Core

Single-app Next.js App Router foundation for SFMS with OIDC auth (NextAuth), protected route groups, and a typed API/query layer.

## Requirements

- Node.js 22+
- pnpm 10+
- Running IdentityService and API Gateway

## API Gateway and Auth URLs

The frontend uses two base URLs from env:

- **`NEXT_PUBLIC_API_URL`** — All business API calls (investors, admin, market-data, sentiment, etc.) go through the API Gateway. Set this to the gateway base URL (e.g. `https://localhost:5000`).
- **`NEXT_PUBLIC_AUTH_AUTHORITY`** — OAuth login, token refresh, well-known, and sign-out hit the Identity Service directly. Set this to the Identity Service URL (e.g. `https://localhost:44301`).

**Optional: route auth through the gateway** — For a single entry point or simpler CORS:

1. Set `NEXT_PUBLIC_AUTH_AUTHORITY` to the gateway URL (same as `NEXT_PUBLIC_API_URL`, e.g. `https://localhost:5000`).
2. No code changes; only env configuration. The gateway forwards `/connect/*` and `/api/identity/*` to Identity.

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

## Registration

- `/auth/register` — split **Investor** vs **Specialist** self-service flows. Investors submit account + profile fields + an identity document as multipart to `POST /api/public/registration/investor` via the gateway. Specialists submit a pending application to `POST /api/public/registration/specialist` and are told to wait for admin approval.
- Admin users with `SmartFund.Staffing.ApproveSpecialistRegistration` can open **Admin → Specialist applications** (`/admin/iam/specialists`) to approve or reject pending specialist registrations.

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
