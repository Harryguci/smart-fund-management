# SFMS UI screenshots (final report)

Captured from **http://152.42.254.211:3000/** on 2026-05-19.

| File | Screen | Account |
| :--- | :--- | :--- |
| `01-landing.png` | Public landing | — |
| `02-signin-oidc.png` | Identity Service login (OIDC) | — |
| `03-register.png` | Investor registration | — |
| `04-investor-dashboard.png` | Investor dashboard | `huyquang0028@gmail.com` |
| `05-investor-balances.png` | Balances / certificates | investor |
| `06-ekyc.png` | eKYC upload | investor |
| `07-investor-sentiment.png` | Market sentiment | investor |
| `08-admin-wallets.png` | Admin wallets | `admin` |
| `09-admin-nav.png` | NAV calculation | admin |
| `10-admin-nav-reports.png` | NAV reports | admin |
| `11-admin-rag.png` | Financial RAG | admin |
| `12-admin-sentiment.png` | AI sentiment | admin |
| `13-admin-forecast.png` | Price forecast | admin |
| `14-admin-flows.png` | Predictive flows | admin |
| `15-admin-audit.png` | Audit log | admin |
| `16-admin-dashboard.png` | Admin dashboard | admin |
| `17-admin-ekyc.png` | eKYC review queue | admin |
| `18-admin-payments.png` | Payment reconciliation | admin |
| `19-admin-orders.png` | Rebalancing orders | admin |

## Re-capture

```bash
npx playwright install chromium
node etc/scripts/capture-report-screenshots.mjs
```

**Note:** OIDC authority is exposed via ngrok; the capture script sends `ngrok-skip-browser-warning` and uses a custom User-Agent to bypass the interstitial page.

**Browser MCP:** For interactive capture in Cursor, connect the Browser MCP extension tab first, then use the same URLs and credentials.
