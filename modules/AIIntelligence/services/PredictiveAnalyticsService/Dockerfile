FROM python:3.11-slim

WORKDIR /app

ENV PYTHONUNBUFFERED=1 \
    PYTHONDONTWRITEBYTECODE=1 \
    PIP_DEFAULT_TIMEOUT=600 \
    POETRY_HTTP_TIMEOUT=600

RUN python -m pip install --no-cache-dir --default-timeout=600 --retries 10 \
    --trusted-host pypi.org --trusted-host files.pythonhosted.org --trusted-host pypi.python.org \
    poetry==1.8.3 && \
    poetry config virtualenvs.create false && \
    poetry config certificates.pypi.cert false && \
    poetry config installer.max-workers 1

COPY pyproject.toml poetry.lock* ./
RUN poetry install --only main --no-interaction --no-ansi --no-root

COPY app ./app

EXPOSE 8002

CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8002"]
