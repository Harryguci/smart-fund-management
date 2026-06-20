# Security Policy

## Reporting a Vulnerability

If you discover a security issue, please **do not** open a public GitHub issue with exploit details. Contact the maintainers privately with a description and reproduction steps.

## Secrets and Environment Variables

**Never commit real secrets to this repository.**

| Rule | Detail |
|------|--------|
| Local / Docker config | Copy `.env.example` → `.env` in each module directory before `docker compose up` |
| Git | `.env`, `.env.*` (except `*.example`) are gitignored |
| appsettings.json | Secret fields are empty; override via environment variables (`Section__Key`) or Docker `env_file` |

### Required rotation (if keys were ever committed)

Before making this repository public, **revoke and regenerate** any credentials that may have appeared in git history:

| Provider | Variables | Action |
|----------|-----------|--------|
| DeepSeek | `DEEPSEEK_API_KEY` | Revoke in DeepSeek console |
| PayOS | `PAYOS_CLIENT_ID`, `PAYOS_API_KEY`, `PAYOS_CHECKSUM_KEY` | Rotate in PayOS merchant dashboard |
| Google Cloud / Gemini | `GEMINI_API_KEY`, `GeminiOcr__ApiKey`, `VOYAGE_API_KEY` | Regenerate API keys |
| VNStock | `VNSTOCK_API_KEY` | Regenerate on VNStock |
| Luxand | `Luxand__LicenseKey` | Contact Luxand or rotate license |
| Ngrok | `NGROK_AUTHTOKEN` | Revoke and create new authtoken |
| Internal | `INTERNAL_API_KEY`, `INTERNAL_AUDIT_API_KEY`, `FACE_LOGIN_ASSERTION_SIGNING_KEY` | `openssl rand -hex 32` |
| OAuth dev | `AUTH_CLIENT_SECRET`, `OpenIddict__Applications__*_ClientSecret` | Regenerate in Identity migrator / OpenIddict |
| NextAuth | `NEXTAUTH_SECRET` | `openssl rand -base64 32` |

Scrubbing git history does **not** replace rotation — assume any previously committed key is compromised.

### Environment variable reference by module

#### Investor Management (`modules/InvestorManagement/.env`)

- `POSTGRES_PASSWORD`, `POSTGRES_USER`
- `REDIS_PASSWORD`
- `RABBITMQ_PASSWORD`, `RABBITMQ_USER`
- `INTERNAL_API_KEY`, `INTERNAL_AUDIT_API_KEY`
- `FACE_LOGIN_ASSERTION_SIGNING_KEY`
- `OAUTH_CLIENT_SECRET`
- `PAYOS_CLIENT_ID`, `PAYOS_API_KEY`, `PAYOS_CHECKSUM_KEY` (production only; use mocks for local dev)
- `VNSTOCK_API_KEY`

#### AI services (per-service `.env` next to `docker-compose.yml`)

- `DEEPSEEK_API_KEY`, `GEMINI_API_KEY`, `VOYAGE_API_KEY`, `LLM_API_KEY`
- Database URLs with credentials from IM stack `.env`

#### Frontend (`smartfund-frontend/.env` or `.env.prod`)

- `NEXTAUTH_SECRET`, `AUTH_CLIENT_SECRET`
- `NEXT_PUBLIC_*` (non-secret but build-time)

#### Gateway (`env.gateway.example` → `.env` at repo root)

- `LOCAL_AI_TUNNEL_URL` (optional)

### Git history scrub

After removing secrets from tracked files, run the scrub script (see `scripts/scrub-git-secrets.sh`) on a backup clone before the first public push.
