-- OpenIddict InvestorPortal_App URIs for gateway VPS (smartfund.ddns.net -> 152.42.254.211).
-- Run on IM VPS:
--   docker exec -i sfms-postgres psql -U sfms -d sfms_identity < infrastructure/scripts/fix-investor-portal-redirect-uris-vps.sql

UPDATE "OpenIddictApplications"
SET "RedirectUris" = '["https://smartfund.ddns.net/api/auth/callback/abp","http://smartfund.ddns.net:3000/api/auth/callback/abp","https://smartfund.ddns.net:3000/api/auth/callback/abp","http://152.42.254.211:3000/api/auth/callback/abp","https://152.42.254.211:3000/api/auth/callback/abp","http://localhost:3000/api/auth/callback/abp","https://localhost:3000/api/auth/callback/abp"]',
    "PostLogoutRedirectUris" = '["https://smartfund.ddns.net","https://smartfund.ddns.net/auth/signout","http://smartfund.ddns.net:3000","http://smartfund.ddns.net:3000/auth/signout","https://smartfund.ddns.net:3000","https://smartfund.ddns.net:3000/auth/signout","http://152.42.254.211:3000","http://152.42.254.211:3000/auth/signout","https://152.42.254.211:3000","https://152.42.254.211:3000/auth/signout","http://localhost:3000","http://localhost:3000/auth/signout","https://localhost:3000","https://localhost:3000/auth/signout"]'
WHERE "ClientId" = 'InvestorPortal_App';
