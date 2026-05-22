# SFMS UI screenshots (final report)

Captured from **http://152.42.254.211:3000/** on 2026-05-19 (bổ sung `20`–`21` khi chạy lại script).

## Ánh xạ Hình 3.x ↔ file (Chương 3)

| Hình | File | Màn hình (theo UI) | Đường dẫn |
| :---: | :--- | :--- | :--- |
| 3.1 | `01-landing.png` | Trang chủ cổng công khai | `/` |
| 3.2 | `02-signin-oidc.png` | Đăng nhập Identity (OIDC) | `/auth/signin` |
| 3.3 | `03-register.png` | Đăng ký nhà đầu tư | `/auth/register` |
| 3.4 | `04-investor-dashboard.png` | Bảng điều khiển nhà đầu tư | `/dashboard` |
| 3.5 | `05-investor-balances.png` | Số dư, nạp PayOS, phát hành/rút CCQ | `/balances` |
| 3.6 | `06-ekyc.png` | eKYC nhà đầu tư (placeholder) | `/ekyc` |
| 3.7 | `07-investor-sentiment.png` | Tâm lý thị trường (nhà đầu tư) | `/sentiment` |
| 3.8 | `08-admin-wallets.png` | Wallet Search — ví nhà đầu tư | `/admin/wallets` |
| 3.9 | `09-admin-nav.png` | NAV Calculation | `/admin/accounting/nav` |
| 3.10 | `10-admin-nav-reports.png` | Published NAV Reports | `/admin/accounting/nav/reports` |
| 3.11 | `11-admin-rag.png` | Financial RAG | `/admin/ai/rag` |
| 3.12 | `12-admin-sentiment.png` | Market Sentiment (admin) | `/admin/ai/sentiment` |
| 3.13 | `13-admin-forecast.png` | Flow Forecast (AI) | `/admin/ai/forecast` |
| 3.14 | `14-admin-flows.png` | Net Flows & Liquidity (theo dõi) | `/admin/flows` |
| 3.15 | `15-admin-audit.png` | Audit log | `/admin/audit` |
| 3.16 | `16-admin-dashboard.png` | Admin dashboard | `/admin` |
| 3.17 | `17-admin-ekyc.png` | eKYC Processing (placeholder) | `/admin/investors/ekyc` |
| 3.18 | `18-admin-payments.png` | Deposit Approvals (PayOS / thủ công) | `/admin/payments` |
| 3.19 | `20-admin-portfolio.png` | Portfolio Holdings + money flows | `/admin/funds/portfolio` |
| 3.20 | `19-admin-orders.png` | Order Management (lệnh CK danh mục) | `/admin/orders` |
| 3.21 | `21-admin-liabilities.png` | Debt & Payables (công nợ) | `/admin/accounting/liabilities` |

> **Lưu ý:** `14-admin-flows.png` là **dự báo/theo dõi thanh khoản AI**, không phải form góp/rút vốn thủ công. Góp/rút vốn (`CapitalContribution` / `CapitalWithdrawal`) nằm trên **Portfolio Holdings** (`20-admin-portfolio.png`).

## Danh sách file gốc

| File | Screen | Account |
| :--- | :--- | :--- |
| `01-landing.png` | Public landing | — |
| `02-signin-oidc.png` | Identity Service login (OIDC) | — |
| `03-register.png` | Investor registration | — |
| `04-investor-dashboard.png` | Investor dashboard | `huyquang0028@gmail.com` |
| `05-investor-balances.png` | Balances / certificates / deposits | investor |
| `06-ekyc.png` | eKYC (placeholder) | investor |
| `07-investor-sentiment.png` | Market sentiment | investor |
| `08-admin-wallets.png` | Wallet Search | `admin` |
| `09-admin-nav.png` | NAV calculation | admin |
| `10-admin-nav-reports.png` | NAV reports | admin |
| `11-admin-rag.png` | Financial RAG | admin |
| `12-admin-sentiment.png` | AI sentiment | admin |
| `13-admin-forecast.png` | Flow Forecast (AI) | admin |
| `14-admin-flows.png` | Net Flows & Liquidity | admin |
| `15-admin-audit.png` | Audit log | admin |
| `16-admin-dashboard.png` | Admin dashboard | admin |
| `17-admin-ekyc.png` | eKYC review (placeholder) | admin |
| `18-admin-payments.png` | Deposit Approvals | admin |
| `19-admin-orders.png` | Order Management | admin |
| `20-admin-portfolio.png` | Portfolio Holdings | admin |
| `21-admin-liabilities.png` | Debt & Payables | admin |

## Re-capture

```bash
npx playwright install chromium
node etc/scripts/capture-report-screenshots.mjs
```

**Note:** OIDC authority is exposed via ngrok; the capture script sends `ngrok-skip-browser-warning` and uses a custom User-Agent to bypass the interstitial page.
