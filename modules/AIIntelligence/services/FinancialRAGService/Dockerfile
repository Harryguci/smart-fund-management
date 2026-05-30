FROM python:3.11-slim

WORKDIR /app

ENV PYTHONUNBUFFERED=1 \
    PYTHONDONTWRITEBYTECODE=1 \
    POETRY_HTTP_TIMEOUT=600 \
    PIP_DEFAULT_TIMEOUT=600

# Install system dependencies for PyMuPDF (fitz) + psycopg2
RUN apt-get update && apt-get install -y --no-install-recommends \
    libgl1 \
    libglib2.0-0 \
    libpq-dev \
    gcc \
    curl \
    && rm -rf /var/lib/apt/lists/*

RUN pip install --no-cache-dir --trusted-host pypi.org --trusted-host files.pythonhosted.org --trusted-host pypi.python.org poetry && \
    poetry config virtualenvs.create false && \
    poetry config certificates.pypi.cert false

COPY pyproject.toml poetry.lock ./
RUN poetry install --without dev --no-interaction --no-ansi --no-root

COPY alembic.ini ./
COPY alembic ./alembic
COPY app ./app

EXPOSE 8001

# Health check (supports both Kubernetes and Docker Compose)
HEALTHCHECK --interval=30s --timeout=10s --retries=3 --start-period=15s \
  CMD curl -f http://localhost:8001/health || exit 1

CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8001"]
