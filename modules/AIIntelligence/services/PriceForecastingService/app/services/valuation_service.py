"""Valuation service for calculating fair value using multiple methods."""

from typing import Dict, List, Optional, Tuple
from datetime import datetime
import logging
import numpy as np

from app.integrations.market_data_client import MarketDataClient
from app.integrations.rag_client import RAGClient
from app.db.repositories.valuation_repository import ValuationRepository

logger = logging.getLogger(__name__)


class ValuationService:
    """Service for calculating fair value using DCF, P/E, and P/B methods."""

    def __init__(self, market_client: MarketDataClient, rag_client: RAGClient):
        self.market_client = market_client
        self.rag_client = rag_client

    async def calculate_fair_value(
        self,
        symbol: str,
        methods: List[str] = ["dcf", "pe", "pb"],
        include_sentiment_adjustment: bool = False
    ) -> Dict:
        """
        Calculate fair value using multiple valuation methods.
        
        Args:
            symbol: Stock ticker symbol
            methods: List of valuation methods to use
            include_sentiment_adjustment: Whether to adjust for market sentiment
            
        Returns:
            Dictionary with valuation results
        """
        try:
            # 1. Get current price from market data
            logger.info(f"Fetching market data for {symbol}")
            current_price = await self._get_current_price(symbol)
            
            # 2. Get fundamental metrics from RAG service
            logger.info(f"Fetching fundamental metrics for {symbol}")
            fundamentals = await self._get_fundamental_metrics(symbol)
            
            # 3. Apply valuation methods
            valuations = {}
            
            if "dcf" in methods:
                logger.info(f"Calculating DCF valuation for {symbol}")
                dcf_value, dcf_assumptions = await self._dcf_valuation(
                    symbol, fundamentals, current_price
                )
                valuations["dcf"] = {
                    "value": dcf_value,
                    "assumptions": dcf_assumptions
                }
            
            if "pe" in methods:
                logger.info(f"Calculating P/E valuation for {symbol}")
                pe_value, pe_assumptions = await self._pe_valuation(
                    symbol, fundamentals, current_price
                )
                valuations["pe"] = {
                    "value": pe_value,
                    "assumptions": pe_assumptions
                }
            
            if "pb" in methods:
                logger.info(f"Calculating P/B valuation for {symbol}")
                pb_value, pb_assumptions = await self._pb_valuation(
                    symbol, fundamentals, current_price
                )
                valuations["pb"] = {
                    "value": pb_value,
                    "assumptions": pb_assumptions
                }
            
            # 4. Calculate final target price (weighted average)
            logger.info(f"Calculating final target price for {symbol}")
            final_target_price, method_used = self._calculate_final_target(
                valuations, methods
            )
            
            # 5. Calculate upside/downside percentage
            upside_pct = ((final_target_price - current_price) / current_price) * 100
            
            # 6. Determine rating
            rating = self._determine_rating(upside_pct)
            
            # 7. Build result
            result = {
                "symbol": symbol,
                "dcf_value": valuations.get("dcf", {}).get("value"),
                "pe_based_value": valuations.get("pe", {}).get("value"),
                "pb_based_value": valuations.get("pb", {}).get("value"),
                "final_target_price": round(final_target_price, 2),
                "current_price": round(current_price, 2),
                "upside_downside_pct": round(upside_pct, 2),
                "rating": rating,
                "analysis_date": datetime.utcnow().isoformat(),
                "method_used": method_used,
                "confidence_score": self._calculate_confidence(valuations),
                "assumptions": self._combine_assumptions(valuations)
            }
            
            logger.info(f"Valuation completed for {symbol}: {rating} ({upside_pct:.1f}%)")
            return result
            
        except Exception as e:
            logger.error(f"Failed to calculate fair value for {symbol}: {e}", exc_info=True)
            # Return fallback valuation
            return self._create_fallback_valuation(symbol, current_price=100.0)

    async def _get_current_price(self, symbol: str) -> float:
        """Get current market price for a symbol."""
        try:
            quote_data = await self.market_client.get_latest_quote(symbol)
            # Extract price from quote data
            return float(quote_data.get("lastPrice", 100.0))
        except Exception as e:
            logger.warning(f"Failed to get current price for {symbol}: {e}, using fallback")
            return 100.0

    async def _get_fundamental_metrics(self, symbol: str) -> Dict:
        """Extract fundamental metrics from financial documents."""
        try:
            metrics = [
                "revenue_growth",
                "net_income",
                "eps",
                "book_value",
                "beta",
                "free_cash_flow"
            ]
            
            fundamentals = await self.rag_client.get_financial_metrics(symbol, metrics)
            
            # Apply defaults for missing metrics
            defaults = {
                "revenue_growth": 0.05,  # 5% default growth
                "net_income": 100_000_000,  # $100M default
                "eps": 5.0,  # $5 EPS default
                "book_value": 50.0,  # $50 book value per share
                "beta": 1.0,  # Market beta of 1.0
                "free_cash_flow": 80_000_000  # $80M FCF default
            }
            
            for metric, default in defaults.items():
                if metric not in fundamentals or fundamentals[metric] is None:
                    fundamentals[metric] = default
                    logger.info(f"Using default {metric}={default} for {symbol}")
            
            return fundamentals
            
        except Exception as e:
            logger.warning(f"Failed to get fundamentals for {symbol}: {e}, using defaults")
            return {
                "revenue_growth": 0.05,
                "net_income": 100_000_000,
                "eps": 5.0,
                "book_value": 50.0,
                "beta": 1.0,
                "free_cash_flow": 80_000_000
            }

    async def _dcf_valuation(
        self, symbol: str, fundamentals: Dict, current_price: float
    ) -> Tuple[Optional[float], Dict]:
        """
        Perform Discounted Cash Flow valuation.
        
        Simplified DCF model:
        1. Project free cash flows for 5 years
        2. Calculate terminal value
        3. Discount to present value
        """
        try:
            # Extract inputs
            fcf = fundamentals.get("free_cash_flow", 80_000_000)  # Starting FCF
            growth_rate = fundamentals.get("revenue_growth", 0.05)  # Growth rate
            discount_rate = 0.10  # 10% discount rate (WACC)
            terminal_growth = 0.02  # 2% terminal growth
            
            # Project cash flows for 5 years
            projected_cash_flows = []
            for year in range(1, 6):
                projected_fcf = fcf * ((1 + growth_rate) ** year)
                projected_cash_flows.append(projected_fcf)
            
            # Calculate terminal value (Gordon Growth Model)
            terminal_fcf = projected_cash_flows[-1] * (1 + terminal_growth)
            terminal_value = terminal_fcf / (discount_rate - terminal_growth)
            
            # Discount all cash flows to present value
            present_values = []
            for year, cash_flow in enumerate(projected_cash_flows, 1):
                pv = cash_flow / ((1 + discount_rate) ** year)
                present_values.append(pv)
            
            # Discount terminal value
            terminal_pv = terminal_value / ((1 + discount_rate) ** 5)
            
            # Sum all present values
            total_enterprise_value = sum(present_values) + terminal_pv
            
            # Adjust for debt and cash (simplified)
            # Assume net debt = 0 for simplicity
            equity_value = total_enterprise_value
            
            # Convert to per-share value (need shares outstanding)
            # Use default shares outstanding if not available
            shares_outstanding = 50_000_000  # Default 50M shares
            dcf_per_share = equity_value / shares_outstanding
            
            assumptions = {
                "starting_fcf": fcf,
                "growth_rate": growth_rate,
                "discount_rate": discount_rate,
                "terminal_growth": terminal_growth,
                "shares_outstanding": shares_outstanding,
                "projected_years": 5
            }
            
            return float(dcf_per_share), assumptions
            
        except Exception as e:
            logger.error(f"DCF calculation failed for {symbol}: {e}")
            return None, {"error": str(e)}

    async def _pe_valuation(
        self, symbol: str, fundamentals: Dict, current_price: float
    ) -> Tuple[Optional[float], Dict]:
        """
        Perform P/E ratio based valuation.
        
        Uses industry average P/E ratio applied to company EPS.
        """
        try:
            eps = fundamentals.get("eps", 5.0)
            
            # Determine industry P/E ratio based on symbol/sector
            # In production, this would come from a database or API
            industry_pe = self._get_industry_pe(symbol)
            
            # Apply P/E valuation
            pe_value = eps * industry_pe
            
            assumptions = {
                "eps": eps,
                "industry_pe": industry_pe,
                "method": "industry_comparison"
            }
            
            return float(pe_value), assumptions
            
        except Exception as e:
            logger.error(f"P/E valuation failed for {symbol}: {e}")
            return None, {"error": str(e)}

    async def _pb_valuation(
        self, symbol: str, fundamentals: Dict, current_price: float
    ) -> Tuple[Optional[float], Dict]:
        """
        Perform Price-to-Book ratio based valuation.
        
        Uses industry average P/B ratio applied to company book value.
        """
        try:
            book_value_per_share = fundamentals.get("book_value", 50.0)
            
            # Determine industry P/B ratio based on symbol/sector
            # In production, this would come from a database or API
            industry_pb = self._get_industry_pb(symbol)
            
            # Apply P/B valuation
            pb_value = book_value_per_share * industry_pb
            
            assumptions = {
                "book_value_per_share": book_value_per_share,
                "industry_pb": industry_pb,
                "method": "industry_comparison"
            }
            
            return float(pb_value), assumptions
            
        except Exception as e:
            logger.error(f"P/B valuation failed for {symbol}: {e}")
            return None, {"error": str(e)}

    def _get_industry_pe(self, symbol: str) -> float:
        """Get industry average P/E ratio for a symbol's sector."""
        # Simplified - in production, this would be database-driven
        # Mapping symbols to industries/sectors
        tech_symbols = ["AAPL", "MSFT", "GOOGL", "AMZN", "TSLA"]
        finance_symbols = ["JPM", "BAC", "WFC", "GS"]
        consumer_symbols = ["PG", "KO", "PEP", "WMT"]
        
        if symbol.upper() in tech_symbols:
            return 25.0  # Tech industry P/E
        elif symbol.upper() in finance_symbols:
            return 12.0  # Finance industry P/E
        elif symbol.upper() in consumer_symbols:
            return 20.0  # Consumer goods P/E
        else:
            return 15.0  # General market P/E

    def _get_industry_pb(self, symbol: str) -> float:
        """Get industry average P/B ratio for a symbol's sector."""
        # Simplified - in production, this would be database-driven
        tech_symbols = ["AAPL", "MSFT", "GOOGL", "AMZN", "TSLA"]
        finance_symbols = ["JPM", "BAC", "WFC", "GS"]
        consumer_symbols = ["PG", "KO", "PEP", "WMT"]
        
        if symbol.upper() in tech_symbols:
            return 5.0  # Tech industry P/B
        elif symbol.upper() in finance_symbols:
            return 1.2  # Finance industry P/B
        elif symbol.upper() in consumer_symbols:
            return 4.0  # Consumer goods P/B
        else:
            return 2.5  # General market P/B

    def _calculate_final_target(
        self, valuations: Dict, methods: List[str]
    ) -> Tuple[float, str]:
        """Calculate final target price from multiple valuation methods."""
        valid_values = []
        
        for method in methods:
            if method in valuations and valuations[method]["value"] is not None:
                valid_values.append(valuations[method]["value"])
        
        if not valid_values:
            return 100.0, "fallback"
        
        # Use simple average for now
        # In production, could weight based on confidence or method suitability
        final_price = sum(valid_values) / len(valid_values)
        
        if len(valid_values) == 1:
            method_used = methods[0]
        else:
            method_used = "ensemble"
        
        return final_price, method_used

    def _determine_rating(self, upside_pct: float) -> str:
        """Determine valuation rating based on upside percentage."""
        if upside_pct > 15:
            return "Undervalued"
        elif upside_pct < -15:
            return "Overvalued"
        else:
            return "Fair"

    def _calculate_confidence(self, valuations: Dict) -> float:
        """Calculate confidence score based on agreement between methods."""
        valid_values = []
        
        for method, data in valuations.items():
            if data["value"] is not None:
                valid_values.append(data["value"])
        
        if len(valid_values) < 2:
            return 0.6  # Low confidence if only one method
        
        # Calculate coefficient of variation (lower = more agreement)
        mean_val = np.mean(valid_values)
        std_val = np.std(valid_values)
        
        if mean_val == 0:
            cv = 0
        else:
            cv = std_val / mean_val
        
        # Convert to confidence score (higher agreement = higher confidence)
        # cv of 0.1 (10% variation) gives 0.9 confidence
        confidence = max(0.5, 1.0 - cv)
        
        return round(confidence, 2)

    def _combine_assumptions(self, valuations: Dict) -> Dict:
        """Combine assumptions from all valuation methods."""
        combined = {}
        
        for method, data in valuations.items():
            if data["assumptions"]:
                combined[f"{method}_assumptions"] = data["assumptions"]
        
        return combined

    def _create_fallback_valuation(
        self, symbol: str, current_price: float = 100.0
    ) -> Dict:
        """Create a fallback valuation when real calculation fails."""
        from datetime import datetime
        
        # Simple fallback: 10% upside
        target_price = current_price * 1.1
        upside_pct = 10.0
        
        return {
            "symbol": symbol,
            "dcf_value": None,
            "pe_based_value": None,
            "pb_based_value": None,
            "final_target_price": round(target_price, 2),
            "current_price": round(current_price, 2),
            "upside_downside_pct": round(upside_pct, 2),
            "rating": "Undervalued",
            "analysis_date": datetime.utcnow().isoformat(),
            "method_used": "fallback",
            "confidence_score": 0.5,
            "assumptions": {"fallback_reason": "Valuation calculation failed"}
        }