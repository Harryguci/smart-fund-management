from fastapi import APIRouter

from app.api.v1.endpoints import forecast, valuation, recommendations, stress_test, backtest

api_router = APIRouter()

# Include all API endpoints
api_router.include_router(forecast.router, prefix="/forecast", tags=["forecast"])
api_router.include_router(valuation.router, prefix="/valuation", tags=["valuation"])
api_router.include_router(recommendations.router, prefix="/recommendations", tags=["recommendations"])
api_router.include_router(stress_test.router, prefix="/stress-test", tags=["stress-test"])
api_router.include_router(backtest.router, prefix="/backtest", tags=["backtest"])
