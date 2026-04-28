#!/bin/bash
echo "Starting VnStock Microservice on port 5050..."
source .venv/bin/activate
uvicorn main:app --reload --port 5050
