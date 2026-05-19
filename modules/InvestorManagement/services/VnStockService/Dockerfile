FROM python:3.11-slim

ENV PYTHONIOENCODING=utf-8 \
    LANG=C.UTF-8

WORKDIR /app

# Install system dependencies if needed (for pandas/vnstock)
RUN apt-get update && apt-get install -y \
    build-essential \
    curl \
    && rm -rf /var/lib/apt/lists/*

# Copy requirements and install dependencies
COPY requirements.txt .
RUN pip install --no-cache-dir --trusted-host pypi.org --trusted-host files.pythonhosted.org --trusted-host pypi.python.org -r requirements.txt

# Copy the source code
COPY . .

# Expose the port the app runs on
EXPOSE 5050

# Run the application
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "5050"]
