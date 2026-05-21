-- Update OpenIddict InvestorPortal_App URIs after IM VPS migration.
-- Run: docker exec -i sfms-postgres psql -U sfms -d sfms_identity -f - < fix-investor-portal-redirect-uris-vps.sql
-- Adjust FRONTEND host if not http://152.42.254.211:3000

UPDATE "OpenIddictApplications"
SET "RedirectUris" = '["http://152.42.254.211:3000/api/auth/callback/abp","http://localhost:3000/api/auth/callback/abp","https://localhost:3000/api/auth/callback/abp","https://152.42.254.211:3000/api/auth/callback/abp"]',
    "PostLogoutRedirectUris" = '["http://152.42.254.211:3000","http://152.42.254.211:3000/auth/signout","http://localhost:3000","http://localhost:3000/auth/signout","https://localhost:3000","https://localhost:3000/auth/signout","https://152.42.254.211:3000","https://152.42.254.211:3000/auth/signout"]'
WHERE "ClientId" = 'InvestorPortal_App';
