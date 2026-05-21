@echo off
REM Start RAG API and Celery Worker for FinancialRAGService
setlocal

set "SERVICE_DIR=e:\Finace\SmartFund\modules\AIIntelligence\services\FinancialRAGService"
set "VENV_PY=%SERVICE_DIR%\.venv\Scripts\python.exe"

echo Starting FinancialRAGService (uvicorn)...
start "FinancialRAGService" "%VENV_PY%" -c ^
  "import sys, os; os.chdir(r'%SERVICE_DIR%'); sys.path.insert(0, r'%SERVICE_DIR%'); os.environ.setdefault('DATABASE_URL', 'postgresql://sfms:changeme_postgres@157.245.48.34:5432/sfms_rag'); os.environ.setdefault('CELERY_BROKER_URL', 'redis://:changeme_redis@157.245.48.34:6379/0'); os.environ.setdefault('CELERY_RESULT_BACKEND', 'redis://:changeme_redis@157.245.48.34:6379/1'); import uvicorn; uvicorn.run('app.main:app', host='0.0.0.0', port=8001)"

timeout /t 3 /nobreak >nul

echo Starting RAG Celery Worker...
start "RAGWorker" "%VENV_PY%" -c ^
  "import sys, os; os.chdir(r'%SERVICE_DIR%'); sys.path.insert(0, r'%SERVICE_DIR%'); os.environ.setdefault('DATABASE_URL', 'postgresql://sfms:changeme_postgres@157.245.48.34:5432/sfms_rag'); os.environ.setdefault('CELERY_BROKER_URL', 'redis://:changeme_redis@157.245.48.34:6379/0'); os.environ.setdefault('CELERY_RESULT_BACKEND', 'redis://:changeme_redis@157.245.48.34:6379/1'); sys.argv = ['celery', '-A', 'app.tasks', 'worker', '--pool=solo', '--without-heartbeat', '--without-gossip', '--without-mingle', '--concurrency=1', '--loglevel=info']; from celery.__main__ import main; main()"

echo.
echo Services started in separate windows.
echo.
pause
