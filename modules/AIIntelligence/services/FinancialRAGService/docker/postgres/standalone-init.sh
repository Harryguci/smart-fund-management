#!/bin/bash
# Creates SmartFund_ETL and enables pgvector on first boot (runs once for empty volume).
set -euo pipefail
if psql -v ON_ERROR_STOP=1 --username "${POSTGRES_USER}" --dbname "postgres" -tc "SELECT 1 FROM pg_database WHERE datname = 'SmartFund_ETL'" | grep -q 1; then
  echo "SmartFund_ETL already exists"
else
  psql -v ON_ERROR_STOP=1 --username "${POSTGRES_USER}" --dbname "postgres" -c 'CREATE DATABASE "SmartFund_ETL";'
fi
psql -v ON_ERROR_STOP=1 --username "${POSTGRES_USER}" --dbname "sfms_rag" <<-EOSQL
  CREATE EXTENSION IF NOT EXISTS vector;
EOSQL
psql -v ON_ERROR_STOP=1 --username "${POSTGRES_USER}" --dbname "SmartFund_ETL" <<-EOSQL
  CREATE EXTENSION IF NOT EXISTS vector;
EOSQL
