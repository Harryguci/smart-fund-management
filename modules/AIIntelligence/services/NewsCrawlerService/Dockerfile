# ── Multi-stage Dockerfile for NewsCrawlerService ─────────────────────────────
FROM python:3.11-slim AS base

ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1 \
    PIP_NO_CACHE_DIR=1

WORKDIR /app

# System deps for lxml
RUN apt-get update && apt-get install -y --no-install-recommends \
    gcc \
    libxml2-dev \
    libxslt1-dev \
    && rm -rf /var/lib/apt/lists/*

# ── Dependencies ───────────────────────────────────────────────────────────────
FROM base AS builder

RUN pip install --trusted-host pypi.org --trusted-host files.pythonhosted.org --trusted-host pypi.python.org poetry==1.8.3
COPY pyproject.toml ./

RUN poetry config certificates.pypi.cert false \
    && poetry config virtualenvs.in-project true \
    && poetry lock \
    && poetry install --only main --no-root

# ── Runtime ────────────────────────────────────────────────────────────────────
FROM base AS runtime

COPY --from=builder /app/.venv /app/.venv
ENV PATH="/app/.venv/bin:$PATH"

COPY app ./app

# Data directory for JSON file storage
RUN mkdir -p /app/data/articles

EXPOSE 8007

HEALTHCHECK --interval=30s --timeout=10s --start-period=15s --retries=3 \
    CMD python -c "import urllib.request; urllib.request.urlopen('http://localhost:8007/health')"

CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8007", "--workers", "1"]
