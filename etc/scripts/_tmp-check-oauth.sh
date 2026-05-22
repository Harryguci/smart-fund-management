#!/usr/bin/env bash
set -eu

echo "=== OpenIddict InvestorPortal_App ==="
docker exec sfms-postgres psql -U sfms -d sfms_identity -c \
  "SELECT \"ClientId\", \"RedirectUris\" FROM \"OpenIddictApplications\" WHERE \"ClientId\" = 'InvestorPortal_App';"

echo "=== Admin user ==="
docker exec sfms-postgres psql -U sfms -d sfms_identity -c \
  "SELECT \"UserName\", \"IsActive\" FROM \"AbpUsers\" WHERE \"UserName\" = 'admin' LIMIT 1;"

echo "=== Identity logs (last 25) ==="
docker logs sfms-identity-service --tail 25 2>&1
