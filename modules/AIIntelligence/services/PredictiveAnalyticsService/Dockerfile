FROM python:3.11-slim

WORKDIR /app

ENV PYTHONUNBUFFERED=1 \
    PYTHONDONTWRITEBYTECODE=1

RUN pip install --no-cache-dir --trusted-host pypi.org --trusted-host files.pythonhosted.org --trusted-host pypi.python.org poetry && \
    poetry config virtualenvs.create false && \
    poetry config certificates.pypi.cert false

COPY pyproject.toml ./
RUN poetry install --only main --no-interaction --no-ansi --no-root

COPY app ./app

EXPOSE 8002

CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8002"]
