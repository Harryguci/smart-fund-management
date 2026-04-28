#!/usr/bin/env bash
# =============================================================================
# SFMS - Run All Services (including API Gateway)
# =============================================================================
# Prerequisites:
#   - .NET 10 SDK
#   - Docker (for Postgres, Redis, RabbitMQ)
#   - Python 3.11+ with poetry or uvicorn (for AI services)
#   - On first run: delete postgres volume if DBs missing (e.g. sfms_rag)
#
# Usage: ./run-all-services.sh [--infra-only | --skip-infra | --help]
#
# Gateway: https://localhost:5000  |  Swagger: https://localhost:5000/swagger
# =============================================================================

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
IM_MODULE="$SCRIPT_DIR/InvestorManagement"
AI_MODULE="$SCRIPT_DIR/AIIntelligence"

# Service URLs (must match ApiGateway appsettings)
IDENTITY_URL="https://localhost:44301"
INVESTOR_PROFILE_URL="https://localhost:44302"
EKYC_URL="https://localhost:44368"
COMPLIANCE_URL="https://localhost:44369"
AUDIT_URL="https://localhost:44370"
FUND_BALANCE_URL="https://localhost:44371"
PAYMENT_URL="https://localhost:7028"
NOTIFICATION_URL="https://localhost:44373"
TRADING_URL="https://localhost:44374"
GATEWAY_URL="https://localhost:5000"
SENTIMENT_PORT=8000
RAG_PORT=8001
ANALYTICS_PORT=8002
MARKET_DATA_PORT=5200

# PIDs for cleanup
declare -a PIDS=()
INFRA_STARTED=false

cleanup() {
  echo ""
  echo "[run-all] Shutting down services..."
  for pid in "${PIDS[@]}"; do
    if kill -0 "$pid" 2>/dev/null; then
      kill "$pid" 2>/dev/null || true
    fi
  done
  echo "[run-all] Done."
  exit 0
}

trap cleanup SIGINT SIGTERM

usage() {
  cat << EOF
Usage: $0 [OPTIONS]

Run all SFMS services including infrastructure and API Gateway.

Options:
  --infra-only    Start only Postgres, Redis, RabbitMQ
  --skip-infra    Assume infra is running; start services only
  --help          Show this help
EOF
}

wait_for_port() {
  local host="$1"
  local port="$2"
  local name="$3"
  local max=${4:-60}
  local n=0
  local check_cmd=""
  if command -v nc &>/dev/null; then
    check_cmd="nc -z $host $port"
  else
    check_cmd="(echo >/dev/tcp/$host/$port) 2>/dev/null"
  fi
  while ! eval "$check_cmd"; do
    n=$((n + 1))
    if [ "$n" -ge "$max" ]; then
      echo "[run-all] ERROR: $name did not become ready in time (port $port)"
      exit 1
    fi
    sleep 1
  done
  echo "[run-all] $name ready on port $port"
}

start_infrastructure() {
  if [ "$INFRA_STARTED" = true ]; then return; fi
  echo "[run-all] Starting infrastructure (Postgres, Redis, RabbitMQ)..."
  cd "$IM_MODULE"
  docker compose up -d postgres redis rabbitmq
  cd "$REPO_ROOT"
  INFRA_STARTED=true

  echo "[run-all] Waiting for infrastructure..."
  wait_for_port localhost 5432 "PostgreSQL"
  wait_for_port localhost 6379 "Redis"
  wait_for_port localhost 5672 "RabbitMQ"
  sleep 3
}

start_dotnet_service() {
  local name="$1"
  local proj="$2"
  local urls="${3:-}"
  local env_extra="${4:-}"
  echo "[run-all] Starting $name..."
  local fullpath="$IM_MODULE/$proj"
  if [ ! -f "$fullpath" ]; then
    echo "[run-all] WARN: Project not found: $fullpath"
    return 1
  fi
  (
    export ASPNETCORE_ENVIRONMENT=Development
    [ -n "$urls" ] && export ASPNETCORE_URLS="$urls"
    cd "$REPO_ROOT" && dotnet run --project "$fullpath" --no-build
  ) >> /tmp/sfms-"$(echo "$name" | tr ' ' '-')".log 2>&1 &
  PIDS+=($!)
  sleep 2
}

start_python_service() {
  local name="$1"
  local dir="$2"
  local port="$3"
  local env_extra="${4:-}"
  echo "[run-all] Starting $name on port $port..."
  if [ -n "$env_extra" ]; then eval export "$env_extra"; fi
  (
    cd "$dir"
    if command -v poetry &>/dev/null; then
      poetry run uvicorn app.main:app --host 0.0.0.0 --port "$port"
    else
      python -m uvicorn app.main:app --host 0.0.0.0 --port "$port"
    fi
  ) >> /tmp/sfms-"$(echo "$name" | tr ' ' '-')".log 2>&1 &
  PIDS+=($!)
  sleep 1
}

start_celery_worker() {
  local name="$1"
  local dir="$2"
  local env_extra="${3:-}"
  echo "[run-all] Starting Celery worker: $name..."
  if [ -n "$env_extra" ]; then eval export "$env_extra"; fi
  (
    cd "$dir"
    if command -v poetry &>/dev/null; then
      poetry run celery -A app.tasks worker --pool=solo --without-heartbeat --without-gossip --without-mingle --concurrency=1 --loglevel=info
    else
      python -m celery -A app.tasks worker --pool=solo --without-heartbeat --without-gossip --without-mingle --concurrency=1 --loglevel=info
    fi
  ) >> /tmp/sfms-"$(echo "$name" | tr ' ' '-')".log 2>&1 &
  PIDS+=($!)
  sleep 1
}


# Parse args
SKIP_INFRA=false
INFRA_ONLY=false
for arg in "$@"; do
  case "$arg" in
    --skip-infra) SKIP_INFRA=true ;;
    --infra-only) INFRA_ONLY=true ;;
    --help) usage; exit 0 ;;
  esac
done

echo "[run-all] SFMS - Starting services from $REPO_ROOT"

if [ "$SKIP_INFRA" = false ]; then
  start_infrastructure
fi

if [ "$INFRA_ONLY" = true ]; then
  echo "[run-all] Infrastructure only. Exiting (containers keep running)."
  trap - SIGINT SIGTERM EXIT
  exit 0
fi

# Connection strings for services
PG="Host=localhost;Port=5432;Database=postgres;Username=sfms;Password=changeme_postgres"
REDIS="localhost:6379,password=changeme_redis"
RABBIT="amqp://sfms:changeme_rabbit@localhost:5672/sfms"

# .NET Services (order: Identity first for JWT, then others)
start_dotnet_service "IdentityService" "services/IdentityService/src/IdentityService.HttpApi.Host/IdentityService.HttpApi.Host.csproj" "https://localhost:44301;http://localhost:5001"
sleep 5
wait_for_port localhost 44301 "IdentityService" 30 || true

start_dotnet_service "InvestorProfileService" "services/InvestorProfileService/src/InvestorProfileService.Web/InvestorProfileService.Web.csproj" "https://localhost:44302;http://localhost:5002"
start_dotnet_service "EkycService" "services/EkycService/src/EkycService.HttpApi.Host/EkycService.HttpApi.Host.csproj" "https://localhost:44368;http://localhost:5130"
start_dotnet_service "ComplianceService" "services/ComplianceService/src/ComplianceService.Api/ComplianceService.Api.csproj" "https://localhost:44369;http://localhost:5124"
start_dotnet_service "AuditService" "services/AuditService/src/AuditService.Api/AuditService.Api.csproj" "https://localhost:44370;http://localhost:5007"
start_dotnet_service "FundBalanceService" "services/FundBalanceService/src/FundBalanceService.Api/FundBalanceService.Api.csproj" "https://localhost:44371;http://localhost:5191"
start_dotnet_service "PaymentService" "services/PaymentService/src/PaymentService.Api/PaymentService.Api.csproj" "https://localhost:7028;http://localhost:5026"
start_dotnet_service "NotificationService" "services/NotificationService/src/NotificationService.Api/NotificationService.Api.csproj" "https://localhost:44373;http://localhost:5201"
start_dotnet_service "MarketDataService" "services/MarketDataService/src/MarketDataService.Api/MarketDataService.Api.csproj" "http://localhost:5200"
start_dotnet_service "TradingService" "services/TradingService/src/TradingService.Api/TradingService.Api.csproj" "https://localhost:44374;http://localhost:5074"

# Python AI services
start_python_service "SentimentAnalysisService" "$AI_MODULE/services/SentimentAnalysisService" $SENTIMENT_PORT "DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_sentiment REDIS_URL=redis://:changeme_redis@localhost:6379/0 RABBITMQ_URL=$RABBIT"
start_python_service "FinancialRAGService" "$AI_MODULE/services/FinancialRAGService" $RAG_PORT "DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_rag CELERY_BROKER_URL=redis://:changeme_redis@localhost:6379/0 CELERY_RESULT_BACKEND=redis://:changeme_redis@localhost:6379/1"
start_celery_worker "RAGWorker" "$AI_MODULE/services/FinancialRAGService" "DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_rag CELERY_BROKER_URL=redis://:changeme_redis@localhost:6379/0 CELERY_RESULT_BACKEND=redis://:changeme_redis@localhost:6379/1"
# FundBalance HTTP port 5191 (HTTPS 44371) - use HTTP for service-to-service to avoid cert issues
start_python_service "PredictiveAnalyticsService" "$AI_MODULE/services/PredictiveAnalyticsService" $ANALYTICS_PORT "FUND_BALANCE_SERVICE_URL=http://localhost:5191"

# API Gateway (last)
sleep 3
echo "[run-all] Starting API Gateway..."
start_dotnet_service "ApiGateway" "gateway/ApiGateway/ApiGateway.csproj" "https://localhost:5000;http://localhost:5001"

echo ""
echo "[run-all] All services started. Gateway: $GATEWAY_URL"
echo "[run-all] Swagger: $GATEWAY_URL/swagger"
echo "[run-all] Logs: /tmp/sfms-*.log"
echo "[run-all] Press Ctrl+C to stop."
wait
