# Price Forecasting Service Docker Image
FROM python:3.11-slim

WORKDIR /app

# Install system dependencies
RUN apt-get update && apt-get install -y \
    gcc \
    g++ \
    libpq-dev \
    && rm -rf /var/lib/apt/lists/*

# Install Poetry
RUN pip install --trusted-host pypi.org --trusted-host files.pythonhosted.org --trusted-host pypi.python.org poetry==1.7.1

# Copy project files
COPY pyproject.toml poetry.lock* ./

# Install dependencies
RUN poetry config certificates.pypi.cert false && \
    poetry config virtualenvs.create false && \
    poetry install --only main --no-root

# Copy application code
COPY . .

# Install project
RUN poetry install --only main --no-root

# Create models directory
RUN mkdir -p models

# Expose port
EXPOSE 8000

# Run the application
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]