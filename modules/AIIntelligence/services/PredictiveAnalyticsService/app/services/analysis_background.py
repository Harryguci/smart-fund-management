"""
Background task for scheduled AI analysis report generation.

This module provides:
- A periodic background task that generates reports for all active symbols
- Configurable cron-based scheduling
- Respects scheduler settings from the database
"""

import asyncio
import logging
from datetime import datetime, timezone
from typing import Optional

from app.core.config import settings
from app.db.session import feature_store_session_maker
from app.db.repositories.feature_store import FeatureStoreRepository
from app.services.analysis_agent import AnalysisAgentService
from app.services.market_data_client import fetch_active_symbols
from app.services.cron_utils import is_cron_match

logger = logging.getLogger(__name__)


async def run_scheduled_analysis_reports():
    """Background task to pre-generate AI analysis reports for all active symbols."""
    logger.info("Starting scheduled AI analysis report background task")
    
    while True:
        try:
            async with feature_store_session_maker() as session:
                repo = FeatureStoreRepository(session)
                scheduler_settings = await repo.get_scheduler_settings()
                
                if not scheduler_settings.enabled:
                    logger.debug("Scheduled analysis reports disabled, sleeping 60s before check")
                    await asyncio.sleep(60)
                    continue
                
                # Determine which symbols to process
                symbol_filter = scheduler_settings.symbol_filter or ["*"]
                
                if symbol_filter == ["*"] or symbol_filter == "*":
                    symbols = await fetch_active_symbols()
                    if not symbols:
                        logger.warning("No active symbols fetched, using fallback")
                        symbols = ["AAPL", "VNINDEX"]
                else:
                    symbols = [s.strip().upper() for s in symbol_filter if s.strip()]
                
                if not symbols:
                    logger.warning("No symbols to process for scheduled analysis")
                    await asyncio.sleep(60)
                    continue
                
                logger.info(
                    "Running scheduled analysis report generation for %d symbols: %s",
                    len(symbols),
                    symbols[:5]
                )
                
                service = AnalysisAgentService(repo)
                results = {"completed": 0, "failed": 0, "skipped": 0}
                
                for symbol in symbols:
                    try:
                        logger.debug("Generating scheduled analysis report for %s", symbol)
                        report = await service.generate_report_for_symbol(
                            symbol,
                            force_regenerate=False
                        )
                        if report:
                            if report.status == "completed":
                                results["completed"] += 1
                            elif report.status == "failed":
                                results["failed"] += 1
                            else:
                                results["skipped"] += 1
                        else:
                            results["skipped"] += 1
                    except Exception as e:
                        logger.error("Failed scheduled analysis for %s: %s", symbol, e)
                        results["failed"] += 1
                
                # Update last run timestamp
                await repo.update_scheduler_last_run()
                
                logger.info(
                    "Scheduled analysis report generation complete: "
                    "completed=%d, failed=%d, skipped=%d. "
                    "Next check in 1 hour.",
                    results["completed"],
                    results["failed"],
                    results["skipped"]
                )
            
            # Check every hour; the cron evaluation inside the loop
            # could be optimized in the future to sleep until next cron time
            await asyncio.sleep(3600)
            
        except asyncio.CancelledError:
            logger.info("Scheduled analysis report task cancelled")
            break
        except Exception as e:
            logger.error("Error in scheduled analysis report task: %s", e)
            await asyncio.sleep(300)  # Wait 5 mins before retry on error


async def generate_reports_for_symbols(
    symbols: list[str],
    force_regenerate: bool = False
) -> dict:
    """
    Generate (or regenerate) analysis reports for a list of symbols.
    
    Args:
        symbols: List of symbol tickers, or ["*"] for all active symbols
        force_regenerate: If True, regenerate even if report exists
        
    Returns:
        Dict with summary of results
    """
    results = {"completed": 0, "failed": 0, "skipped": 0, "total": len(symbols)}
    
    async with feature_store_session_maker() as session:
        repo = FeatureStoreRepository(session)
        
        # Resolve ["*"] to all active symbols
        if symbols == ["*"] or symbols == "*":
            symbols = await fetch_active_symbols()
            if not symbols:
                symbols = ["AAPL", "VNINDEX"]
        
        service = AnalysisAgentService(repo)
        
        for symbol in symbols:
            try:
                report = await service.generate_report_for_symbol(
                    symbol,
                    force_regenerate=force_regenerate
                )
                if report:
                    if report.status == "completed":
                        results["completed"] += 1
                    elif report.status == "failed":
                        results["failed"] += 1
                    else:
                        results["skipped"] += 1
                else:
                    results["skipped"] += 1
            except Exception as e:
                logger.error("Failed to generate report for %s: %s", symbol, e)
                results["failed"] += 1
        
        results["total"] = len(symbols)
    
    return results