# Run All SFMS Services

Scripts to start infrastructure (Postgres, Redis, RabbitMQ) and all backend services including the API Gateway.

| Platform | Script                |
|----------|-----------------------|
| Linux/Mac | `run-all-services.sh` |
| Windows  | `run-all-services.bat` |

## Prerequisites

- **.NET 10 SDK** – for .NET services and API Gateway
- **Docker** – for Postgres, Redis, RabbitMQ
- **Python 3.11+** – for AI services (SentimentAnalysis, FinancialRAG, PredictiveAnalytics)
  - Install dependencies: `poetry install` (or `pip install -e .`) in each `modules/AIIntelligence/services/*/` directory
  - Ensure `uvicorn` is available: `python -m uvicorn --version`
- **Trust dev certificate** (once): `dotnet dev-certs https --trust`

## Usage

**Linux/Mac:**
```bash
cd modules
chmod +x run-all-services.sh
./run-all-services.sh
```

**Windows:**
```cmd
cd modules
run-all-services.bat
```

### Options

| Option        | Description                                      |
|---------------|--------------------------------------------------|
| `--infra-only`| Start only Postgres, Redis, RabbitMQ             |
| `--skip-infra`| Skip infra; start services (infra already up)   |
| `--help`      | Show usage                                       |

## Endpoints

| Service   | Port  | URL                         |
|-----------|-------|-----------------------------|
| Gateway   | 5000  | https://localhost:5000      |
| Swagger   | 5000  | https://localhost:5000/swagger |
| Identity  | 44301 | (via Gateway)               |
| Sentiment | 8000  | (via Gateway)               |
| RAG       | 8001  | (via Gateway)               |
| Analytics | 8002  | (via Gateway)               |
| MarketData| 5200  | (via Gateway)               |

## Logs

Service logs are written to `/tmp/sfms-<ServiceName>.log`.

## Windows Notes

- Use **run-all-services.bat** (double-click or run from cmd). Each service opens in its own window; close windows to stop services.
- For the .sh script, use **Git Bash** or **WSL**. Ensure `nc` (netcat) is available for port checks.

## First Run

On first run, Docker will initialize Postgres and run `init-databases.sql`. If you see database errors, ensure the Postgres volume is fresh or run the init script manually.
