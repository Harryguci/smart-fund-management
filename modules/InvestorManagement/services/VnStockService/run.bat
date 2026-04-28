@echo off
echo Starting VnStock Microservice on port 5050...
call .venv\Scripts\activate.bat
uvicorn main:app --reload --port 5050
pause
