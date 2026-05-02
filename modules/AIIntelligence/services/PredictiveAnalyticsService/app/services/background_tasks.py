import asyncio
import logging
from datetime import datetime, timezone
from app.db.session import feature_store_session_maker
from app.db.repositories.feature_store import FeatureStoreRepository
from app.services.price_forecast_service import PriceForecastService
from app.services.market_data_client import fetch_active_symbols

logger = logging.getLogger(__name__)

async def run_scheduled_forecasts():
    """Background task to pre-calculate forecasts for target symbols."""
    logger.info("Starting scheduled forecast background task")
    while True:
        try:
            # Fetch active symbols from MarketDataService
            symbols = await fetch_active_symbols()
            if not symbols:
                logger.warning("No active symbols fetched from MarketDataService, using fallback")
                symbols = ["AAPL", "VNINDEX"] # Minimal fallback

            logger.info("Running periodic forecast update for %d symbols", len(symbols))
            async with feature_store_session_maker() as session:
                repository = FeatureStoreRepository(session)
                service = PriceForecastService(repository)
                
                for symbol in symbols:
                    try:
                        logger.debug("Generating scheduled forecast for %s", symbol)
                        await service.get_price_forecast(symbol, force_refresh=True)
                    except Exception as e:
                        logger.error("Failed scheduled forecast for %s: %s", symbol, e)
            
            # Wait for 4 hours before next run
            logger.info("Scheduled forecast update complete. Sleeping for 4 hours.")
            await asyncio.sleep(4 * 3600) 
            
        except asyncio.CancelledError:
            logger.info("Scheduled forecast task cancelled")
            break
        except Exception as e:
            logger.error("Error in scheduled forecast task: %s", e)
            await asyncio.sleep(300) # Wait 5 mins before retry on error
