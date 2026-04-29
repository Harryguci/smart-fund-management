@echo off
setlocal EnableDelayedExpansion
REM =============================================================================
REM SFMS - Run All Services (including API Gateway) - Windows
REM =============================================================================
REM Prerequisites:
REM   - .NET 10 SDK
REM   - Docker Desktop (for Postgres, Redis, RabbitMQ)
REM   - Python 3.11+ venv at AIIntelligence\.venv (uvicorn in venv for AI services)
REM
REM Usage: run-all-services.bat [infra-only] [skip-infra] [help]
REM
REM Gateway: https://localhost:5000  |  Swagger: https://localhost:5000/swagger
REM =============================================================================

set "SCRIPT_DIR=%~dp0"
set "SCRIPT_DIR=%SCRIPT_DIR:~0,-1%"
set "REPO_ROOT=%SCRIPT_DIR%\.."
set "IM_MODULE=%SCRIPT_DIR%\InvestorManagement"
set "AI_MODULE=%SCRIPT_DIR%\AIIntelligence"
set "AI_VENV_PY=%AI_MODULE%\.venv\Scripts\python.exe"

set "RABBIT=amqp://sfms:changeme_rabbit@localhost:5672/sfms"

REM Parse arguments
set "SKIP_INFRA=0"
set "INFRA_ONLY=0"
if not "%~1"=="" for %%a in (%*) do (
  if /i "%%a"=="skip-infra" set "SKIP_INFRA=1"
  if /i "%%a"=="infra-only" set "INFRA_ONLY=1"
  if /i "%%a"=="help" (
    echo Usage: run-all-services.bat [infra-only] [skip-infra] [help]
    echo.
    echo Options:
    echo   infra-only   Start only Postgres, Redis, RabbitMQ
    echo   skip-infra   Assume infra is running; start services only
    echo   help         Show this help
    exit /b 0
  )
)

echo [run-all] SFMS - Starting services from %REPO_ROOT%
echo.

REM Start infrastructure
if %SKIP_INFRA%==0 (
  echo [run-all] Starting infrastructure ^(Postgres, Redis, RabbitMQ^)...
  pushd "%IM_MODULE%"
  docker compose up -d postgres redis rabbitmq
  popd

  echo [run-all] Waiting for infrastructure...
  call :wait_port localhost 5432 PostgreSQL 60
  if errorlevel 1 exit /b 1
  call :wait_port localhost 6379 Redis 60
  if errorlevel 1 exit /b 1
  call :wait_port localhost 5672 RabbitMQ 60
  if errorlevel 1 exit /b 1
  timeout /t 3 /nobreak >nul
)

if %INFRA_ONLY%==1 (
  echo [run-all] Infrastructure only. Containers keep running.
  exit /b 0
)

REM .NET Services - each in its own window
echo [run-all] Starting .NET services...
start "IdentityService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44301;http://localhost:5001 && dotnet run --project %IM_MODULE%\services\IdentityService\src\IdentityService.HttpApi.Host\IdentityService.HttpApi.Host.csproj --no-build"
timeout /t 8 /nobreak >nul
call :wait_port localhost 44301 IdentityService 30
if errorlevel 1 echo [run-all] WARN: IdentityService may not be ready yet

start "InvestorProfileService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44302;http://localhost:5002 && dotnet run --project %IM_MODULE%\services\InvestorProfileService\src\InvestorProfileService.Web\InvestorProfileService.Web.csproj --no-build"
start "EkycService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44368;http://localhost:5130 && dotnet run --project %IM_MODULE%\services\EkycService\src\EkycService.HttpApi.Host\EkycService.HttpApi.Host.csproj --no-build"
start "ComplianceService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44369;http://localhost:5124 && dotnet run --project %IM_MODULE%\services\ComplianceService\src\ComplianceService.Api\ComplianceService.Api.csproj --no-build"
start "AuditService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44370;http://localhost:5007 && dotnet run --project %IM_MODULE%\services\AuditService\src\AuditService.Api\AuditService.Api.csproj --no-build"
start "FundBalanceService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44371;http://localhost:5191 && dotnet run --project %IM_MODULE%\services\FundBalanceService\src\FundBalanceService.Api\FundBalanceService.Api.csproj --no-build"
start "PaymentService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:7028;http://localhost:5026 && dotnet run --project %IM_MODULE%\services\PaymentService\src\PaymentService.Api\PaymentService.Api.csproj --no-build"
start "NotificationService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44373;http://localhost:5201 && dotnet run --project %IM_MODULE%\services\NotificationService\src\NotificationService.Api\NotificationService.Api.csproj --no-build"
start "MarketDataService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=http://localhost:5200 && dotnet run --project %IM_MODULE%\services\MarketDataService\src\MarketDataService.Api\MarketDataService.Api.csproj --no-build"
start "TradingService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44374;http://localhost:5074 && dotnet run --project %IM_MODULE%\services\TradingService\src\TradingService.Api\TradingService.Api.csproj --no-build"
start "AccountingService" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:44375;http://localhost:5205 && dotnet run --project %REPO_ROOT%\modules\Accounting\services\AccountingService\src\AccountingService.HttpApi.Host\AccountingService.HttpApi.Host.csproj --no-build"

timeout /t 3 /nobreak >nul

REM Python AI services
echo [run-all] Starting Python AI services...
REM Bare %AI_VENV_PY%: nested quotes inside cmd /k can misparse and invoke global python on venv python.exe.
REM Use set ""KEY=val"" so CMD does not append the space before && to the value.
start "SentimentAnalysisService" cmd /k "set ""DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_sentiment"" && set ""REDIS_URL=redis://:changeme_redis@localhost:6379/0"" && set ""RABBITMQ_URL=%RABBIT%"" && cd /d %AI_MODULE%\services\SentimentAnalysisService && %AI_VENV_PY% -m uvicorn app.main:app --host 0.0.0.0 --port 8000"
start "FinancialRAGService" cmd /k "set ""DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_rag"" && set ""CELERY_BROKER_URL=redis://:changeme_redis@localhost:6379/0"" && set ""CELERY_RESULT_BACKEND=redis://:changeme_redis@localhost:6379/1"" && cd /d %AI_MODULE%\services\FinancialRAGService && %AI_VENV_PY% -m uvicorn app.main:app --host 0.0.0.0 --port 8001"
start "RAGWorker" cmd /k "set ""DATABASE_URL=postgresql://sfms:changeme_postgres@localhost:5432/sfms_rag"" && set ""CELERY_BROKER_URL=redis://:changeme_redis@localhost:6379/0"" && set ""CELERY_RESULT_BACKEND=redis://:changeme_redis@localhost:6379/1"" && cd /d %AI_MODULE%\services\FinancialRAGService && %AI_VENV_PY% -m celery -A app.tasks worker --pool=solo --without-heartbeat --without-gossip --without-mingle --concurrency=1 --loglevel=info"
start "PredictiveAnalyticsService" cmd /k "set ""FUND_BALANCE_SERVICE_URL=http://localhost:5191"" && cd /d %AI_MODULE%\services\PredictiveAnalyticsService && %AI_VENV_PY% -m uvicorn app.main:app --host 0.0.0.0 --port 8002"
start "NewsCrawlerService" cmd /k "cd /d %AI_MODULE%\services\NewsCrawlerService && %AI_VENV_PY% -m uvicorn app.main:app --host 0.0.0.0 --port 8007"

timeout /t 3 /nobreak >nul


REM API Gateway
echo [run-all] Starting API Gateway...
start "ApiGateway" cmd /k "cd /d %REPO_ROOT% && set ASPNETCORE_ENVIRONMENT=Development && set ASPNETCORE_URLS=https://localhost:5000;http://localhost:5001 && dotnet run --project %IM_MODULE%\gateway\ApiGateway\ApiGateway.csproj --no-build"

echo.
echo [run-all] All services started. Each service runs in its own window.
echo [run-all] Gateway: https://localhost:5000
echo [run-all] Swagger: https://localhost:5000/swagger
echo [run-all] Close each service window to stop it.
echo.
pause
exit /b 0

REM -----------------------------------------------------------------------------
REM Subroutine: wait for port to be ready
REM -----------------------------------------------------------------------------
:wait_port
set "host=%~1"
set "port=%~2"
set "name=%~3"
set "max=%~4"
if "%max%"=="" set "max=60"
set "count=0"

:wait_loop
powershell -NoProfile -Command "try { $c = New-Object System.Net.Sockets.TcpClient('%host%', %port%); $c.Close(); exit 0 } catch { exit 1 }" >nul 2>&1
if %errorlevel% equ 0 (
  echo [run-all] %name% ready on port %port%
  goto :eof
)
set /a count+=1
if %count% geq %max% (
  echo [run-all] ERROR: %name% did not become ready in time (port %port%)
  exit /b 1
)
timeout /t 1 /nobreak >nul
goto wait_loop
