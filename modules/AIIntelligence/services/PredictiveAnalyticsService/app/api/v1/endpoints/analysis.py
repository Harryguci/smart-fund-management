import logging
from fastapi import APIRouter, Depends, HTTPException, Query
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_feature_store_db
from app.db.repositories.feature_store import FeatureStoreRepository
from app.services.analysis_agent import AnalysisAgentService
from app.schemas.price import AnalysisReportResponse

logger = logging.getLogger(__name__)

router = APIRouter()

@router.get("/{symbol}", response_model=AnalysisReportResponse)
async def get_ai_analysis(
    symbol: str,
    db: AsyncSession = Depends(get_feature_store_db),
    force_refresh: bool = Query(False, description="Whether to trigger a new AI generation")
):
    """
    Get the latest AI-generated investment analysis for a ticker.
    If force_refresh is True or no report exists, a new one will be generated.
    """
    repo = FeatureStoreRepository(db)
    
    if not force_refresh:
        report = await repo.get_latest_analysis_report(symbol)
        if report:
            return AnalysisReportResponse(
                symbol=report.symbol,
                generated_at=report.generated_at,
                content=report.content,
                metadata=report.metadata_json,
                forecast_id=report.forecast_id
            )

    # Generate new report
    service = AnalysisAgentService(repo)
    new_report = await service.generate_forecast_report(symbol)
    
    if not new_report:
        raise HTTPException(status_code=404, detail=f"Could not generate analysis for {symbol}")
        
    return AnalysisReportResponse(
        symbol=new_report.symbol,
        generated_at=new_report.generated_at,
        content=new_report.content,
        metadata=new_report.metadata_json,
        forecast_id=new_report.forecast_id
    )
