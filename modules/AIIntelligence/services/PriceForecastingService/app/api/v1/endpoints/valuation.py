from datetime import datetime
from typing import Optional
from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_db
from app.db.repositories.valuation_repository import ValuationRepository
from app.integrations.market_data_client import MarketDataClient
from app.integrations.rag_client import RAGClient
from app.services.valuation_service import ValuationService
from app.schemas.forecast import (
    FairValueRequest,
    FairValueResponse,
    FairValueRequestFrontend,
    FairValueResponseFrontend,
)

router = APIRouter()


async def get_valuation_service():
    """Dependency to get ValuationService instance."""
    market_client = MarketDataClient()
    rag_client = RAGClient()
    return ValuationService(market_client, rag_client)


@router.post("/fair-value", response_model=FairValueResponse)
async def calculate_fair_value(
    request: FairValueRequest,
    db: AsyncSession = Depends(get_db),
    valuation_service: ValuationService = Depends(get_valuation_service),
    tenant_id: Optional[str] = None
):
    """
    UC2: Calculate fair value using DCF, P/E, P/B methods.
    
    This endpoint combines multiple valuation methods to determine the intrinsic
    value of a stock and compare it with the current market price.
    """
    try:
        # Use the real valuation service
        valuation_result = await valuation_service.calculate_fair_value(
            symbol=request.symbol,
            methods=request.methods
        )
        
        # Convert to legacy response format
        return FairValueResponse(
            symbol=valuation_result["symbol"],
            dcf_value=valuation_result.get("dcf_value"),
            pe_based_value=valuation_result.get("pe_based_value"),
            pb_based_value=valuation_result.get("pb_based_value"),
            final_target_price=valuation_result["final_target_price"],
            current_price=valuation_result["current_price"],
            upside_downside_pct=valuation_result["upside_downside_pct"],
            rating=valuation_result["rating"],
            analysis_date=valuation_result["analysis_date"]
        )
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Valuation calculation failed: {str(e)}")


@router.post("/fair-value/frontend", response_model=FairValueResponseFrontend)
async def calculate_fair_value_frontend(
    request: FairValueRequestFrontend,
    db: AsyncSession = Depends(get_db),
    valuation_service: ValuationService = Depends(get_valuation_service),
    tenant_id: Optional[str] = None
):
    """
    Frontend-aligned fair value calculation endpoint.
    
    This endpoint uses the frontend schema (camelCase) and returns
    a response matching the TypeScript interface expectations.
    """
    try:
        # Map frontend request to service parameters
        methods = []
        if request.method == "ensemble":
            methods = ["dcf", "pe", "pb"]
        elif request.method == "dcf":
            methods = ["dcf"]
        elif request.method == "pe":
            methods = ["pe"]
        elif request.method == "pb":
            methods = ["pb"]
        
        # Use the real valuation service
        valuation_result = await valuation_service.calculate_fair_value(
            symbol=request.symbol,
            methods=methods,
            include_sentiment_adjustment=request.include_sentiment_adjustment
        )
        
        # Convert rating to BUY/SELL/HOLD recommendation
        rating_map = {
            "Undervalued": "BUY",
            "Overvalued": "SELL",
            "Fair": "HOLD"
        }
        recommendation = rating_map.get(valuation_result["rating"], "HOLD")
        
        # Convert to frontend response format
        return FairValueResponseFrontend(
            symbol=valuation_result["symbol"],
            current_price=valuation_result["current_price"],
            fair_value=valuation_result["final_target_price"],
            method=valuation_result.get("method_used", "ensemble"),
            upside=valuation_result["upside_downside_pct"],
            recommendation=recommendation,
            confidence_score=valuation_result.get("confidence_score", 0.7),
            assumptions=valuation_result.get("assumptions", {}),
            generated_at=valuation_result["analysis_date"]
        )
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Valuation calculation failed: {str(e)}")


@router.get("/fair-value/{symbol}")
async def get_fair_value_history(
    symbol: str,
    days: int = 30,
    db: AsyncSession = Depends(get_db)
):
    """
    Get historical fair value analyses for a symbol.
    """
    try:
        # TODO: Implement actual historical data retrieval
        return {
            "symbol": symbol,
            "history": [],
            "message": "Historical valuation data will be available once analyses are generated"
        }
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Failed to retrieve history: {str(e)}")


@router.get("/fair-value/{symbol}/latest")
async def get_latest_fair_value(
    symbol: str,
    db: AsyncSession = Depends(get_db)
):
    """
    Get the latest fair value analysis for a symbol.
    """
    try:
        # TODO: Implement actual latest valuation retrieval
        raise HTTPException(
            status_code=404, 
            detail=f"No fair value analysis available for {symbol} yet"
        )
        
    except HTTPException:
        raise
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Failed to retrieve latest valuation: {str(e)}")