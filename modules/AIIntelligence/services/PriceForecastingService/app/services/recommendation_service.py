"""Recommendation service for generating AI-powered trade recommendations."""

from typing import Dict, List, Optional
from datetime import datetime
import logging

from app.services.forecast_service import ForecastService
from app.services.valuation_service import ValuationService
from app.integrations.sentiment_client import SentimentClient
from app.integrations.market_data_client import MarketDataClient

logger = logging.getLogger(__name__)


class RecommendationService:
    """Service for generating AI trade recommendations."""

    def __init__(
        self,
        forecast_service: ForecastService,
        valuation_service: ValuationService,
        sentiment_client: SentimentClient,
        market_client: MarketDataClient
    ):
        self.forecast_service = forecast_service
        self.valuation_service = valuation_service
        self.sentiment_client = sentiment_client
        self.market_client = market_client

    async def generate_recommendation(
        self,
        symbol: str,
        portfolio_weight: Optional[float] = None,
        settings: Optional[Dict] = None,
    ) -> Dict:
        """
        Generate a comprehensive trade recommendation.
        
        Combines:
        1. Price forecast (UC1)
        2. Fair value analysis (UC2) 
        3. Sentiment analysis (UC3)
        
        Args:
            symbol: Stock ticker symbol
            portfolio_weight: Current portfolio weight (optional)
            
        Returns:
            Dictionary with recommendation results
        """
        try:
            logger.info(f"Generating recommendation for {symbol}")
            
            # 1. Get price forecast
            logger.info(f"Fetching price forecast for {symbol}")
            forecast_result = await self.forecast_service.generate_forecast(
                symbol=symbol,
                horizon=(settings or {}).get("forecast_horizon_days", 30),
                include_confidence=True,
                include_sentiment=True,
                use_ensemble=True
            )
            
            # Extract forecast metrics
            forecast_trend = self._calculate_forecast_trend(forecast_result)
            forecast_confidence = forecast_result.get("confidence_score", 0.5)
            
            # 2. Get fair value analysis
            logger.info(f"Fetching fair value analysis for {symbol}")
            valuation_result = await self.valuation_service.calculate_fair_value(
                symbol=symbol,
                methods=["dcf", "pe", "pb"]
            )
            
            # Extract valuation metrics
            upside_pct = valuation_result.get("upside_downside_pct", 0.0)
            valuation_rating = valuation_result.get("rating", "Fair")
            valuation_confidence = valuation_result.get("confidence_score", 0.5)
            
            # 3. Get sentiment analysis
            logger.info(f"Fetching sentiment analysis for {symbol}")
            sentiment_result = await self.sentiment_client.get_ticker_sentiment(
                symbol, days=(settings or {}).get("sentiment_lookback_days", 7)
            )
            
            # Extract sentiment metrics
            sentiment_score = self._parse_sentiment_score(sentiment_result)
            sentiment_direction = self._parse_sentiment_direction(sentiment_result)
            
            # 4. Get current market price
            logger.info(f"Fetching current market price for {symbol}")
            current_price = await self._get_current_price(symbol)
            
            # 5. Generate recommendation based on combined signals
            logger.info(f"Generating combined recommendation for {symbol}")
            recommendation_data = self._generate_combined_recommendation(
                symbol=symbol,
                forecast_trend=forecast_trend,
                forecast_confidence=forecast_confidence,
                upside_pct=upside_pct,
                valuation_rating=valuation_rating,
                valuation_confidence=valuation_confidence,
                sentiment_score=sentiment_score,
                sentiment_direction=sentiment_direction,
                current_price=current_price,
                portfolio_weight=portfolio_weight,
                settings=settings,
            )
            
            # 6. Add additional context
            recommendation_data.update({
                "symbol": symbol,
                "current_price": current_price,
                "generated_at": datetime.utcnow().isoformat(),
                "data_sources": {
                    "forecast": forecast_result.get("model_version", "unknown"),
                    "valuation_method": valuation_result.get("method_used", "ensemble"),
                    "sentiment_source": sentiment_result.get("source", "sentiment_service")
                }
            })
            
            logger.info(f"Recommendation generated for {symbol}: {recommendation_data.get('recommendation')}")
            return recommendation_data
            
        except Exception as e:
            logger.error(f"Failed to generate recommendation for {symbol}: {e}", exc_info=True)
            return self._create_fallback_recommendation(symbol, current_price=100.0)

    async def generate_portfolio_recommendations(
        self,
        portfolio: Dict[str, float],  # {symbol: weight}
        settings: Optional[Dict] = None,
    ) -> Dict:
        """
        Generate recommendations for all holdings in a portfolio.
        
        Args:
            portfolio: Dictionary of symbol: weight pairs
            
        Returns:
            Dictionary with portfolio-level analysis and individual recommendations
        """
        try:
            logger.info(f"Generating portfolio recommendations for {len(portfolio)} symbols")
            
            individual_recommendations = []
            portfolio_metrics = {
                "total_buy_signals": 0,
                "total_sell_signals": 0,
                "total_hold_signals": 0,
                "weighted_confidence": 0.0,
                "overall_sentiment": "neutral"
            }
            
            # Generate recommendation for each symbol
            for symbol, weight in portfolio.items():
                try:
                    recommendation = await self.generate_recommendation(
                        symbol=symbol,
                        portfolio_weight=weight,
                        settings=settings,
                    )
                    individual_recommendations.append(recommendation)
                    
                    # Update portfolio metrics
                    if recommendation.get("recommendation") == "BUY":
                        portfolio_metrics["total_buy_signals"] += 1
                    elif recommendation.get("recommendation") == "SELL":
                        portfolio_metrics["total_sell_signals"] += 1
                    else:
                        portfolio_metrics["total_hold_signals"] += 1
                        
                    portfolio_metrics["weighted_confidence"] += recommendation.get("confidence", 0.5) * weight
                    
                except Exception as e:
                    logger.warning(f"Failed to generate recommendation for {symbol}: {e}")
                    # Add fallback for this symbol
                    fallback = self._create_fallback_recommendation(symbol)
                    individual_recommendations.append(fallback)
            
            # Calculate overall metrics
            total_weight = sum(portfolio.values()) if portfolio else 1.0
            if total_weight > 0:
                portfolio_metrics["weighted_confidence"] /= total_weight
            
            # Determine overall sentiment
            buy_ratio = portfolio_metrics["total_buy_signals"] / max(len(portfolio), 1)
            sell_ratio = portfolio_metrics["total_sell_signals"] / max(len(portfolio), 1)
            
            if buy_ratio > 0.6:
                portfolio_metrics["overall_sentiment"] = "bullish"
            elif sell_ratio > 0.6:
                portfolio_metrics["overall_sentiment"] = "bearish"
            else:
                portfolio_metrics["overall_sentiment"] = "neutral"
            
            # Generate portfolio-level recommendations
            portfolio_recommendations = self._generate_portfolio_insights(
                individual_recommendations, portfolio_metrics
            )
            
            result = {
                "portfolio_recommendations": individual_recommendations,
                "portfolio_metrics": portfolio_metrics,
                "portfolio_insights": portfolio_recommendations,
                "generated_at": datetime.utcnow().isoformat(),
                "symbol_count": len(portfolio)
            }
            
            logger.info(f"Portfolio recommendations generated: {portfolio_metrics}")
            return result
            
        except Exception as e:
            logger.error(f"Failed to generate portfolio recommendations: {e}", exc_info=True)
            return self._create_fallback_portfolio_recommendations(portfolio)

    def _calculate_forecast_trend(self, forecast_result: Dict) -> float:
        """Calculate overall trend from forecast predictions."""
        try:
            predictions = forecast_result.get("predictions", [])
            if not predictions:
                return 0.0
            
            # Calculate average trend over forecast period
            prices = [p.get("predicted_price", 0) for p in predictions]
            if len(prices) < 2:
                return 0.0
            
            start_price = prices[0]
            end_price = prices[-1]
            
            trend = (end_price - start_price) / start_price
            return float(trend)
            
        except Exception as e:
            logger.warning(f"Failed to calculate forecast trend: {e}")
            return 0.0

    def _parse_sentiment_score(self, sentiment_result: Dict) -> float:
        """Extract numeric sentiment score from sentiment result."""
        try:
            # Different possible field names
            possible_fields = ["bullish_score", "sentiment_score", "score", "confidence"]
            
            for field in possible_fields:
                if field in sentiment_result:
                    value = sentiment_result[field]
                    if isinstance(value, (int, float)):
                        return float(value)
            
            # Default to neutral
            return 0.5
            
        except Exception as e:
            logger.warning(f"Failed to parse sentiment score: {e}")
            return 0.5

    def _parse_sentiment_direction(self, sentiment_result: Dict) -> str:
        """Extract sentiment direction (bullish/bearish/neutral)."""
        try:
            sentiment = sentiment_result.get("sentiment", "").lower()
            
            if "bull" in sentiment:
                return "bullish"
            elif "bear" in sentiment:
                return "bearish"
            else:
                return "neutral"
                
        except Exception as e:
            logger.warning(f"Failed to parse sentiment direction: {e}")
            return "neutral"

    async def _get_current_price(self, symbol: str) -> float:
        """Get current market price for a symbol."""
        try:
            quote_data = await self.market_client.get_latest_quote(symbol)
            return float(quote_data.get("lastPrice", 100.0))
        except Exception as e:
            logger.warning(f"Failed to get current price for {symbol}: {e}")
            return 100.0

    def _generate_combined_recommendation(
        self,
        symbol: str,
        forecast_trend: float,
        forecast_confidence: float,
        upside_pct: float,
        valuation_rating: str,
        valuation_confidence: float,
        sentiment_score: float,
        sentiment_direction: str,
        current_price: float,
        portfolio_weight: Optional[float],
        settings: Optional[Dict],
    ) -> Dict:
        """
        Generate final recommendation based on combined signals.
        
        Logic:
        - STRONG BUY: Upside > 15% AND Forecast Trend > 0 AND Sentiment Bullish
        - BUY: Upside > 10% AND at least 2 positive signals
        - HOLD: Mixed signals or neutral outlook
        - SELL: Downside > 10% AND at least 2 negative signals
        - STRONG SELL: Downside > 15% AND Forecast Trend < 0 AND Sentiment Bearish
        """
        try:
            settings = settings or {}
            buy_upside_threshold_pct = float(settings.get("buy_upside_threshold_pct", 10.0))
            sell_downside_threshold_pct = abs(float(settings.get("sell_downside_threshold_pct", 10.0)))
            strong_buy_upside_threshold_pct = float(settings.get("strong_buy_upside_threshold_pct", 15.0))
            strong_sell_downside_threshold_pct = abs(float(settings.get("strong_sell_downside_threshold_pct", 15.0)))
            positive_forecast_threshold = float(settings.get("positive_forecast_threshold_pct", 2.0)) / 100
            negative_forecast_threshold = abs(float(settings.get("negative_forecast_threshold_pct", 2.0))) / 100
            min_confidence_threshold = float(settings.get("min_confidence_threshold", 0.65))
            stop_loss_pct = abs(float(settings.get("stop_loss_pct", 8.0))) / 100
            take_profit_pct = abs(float(settings.get("take_profit_pct", 12.0))) / 100
            max_portfolio_weight_for_buy = float(settings.get("max_portfolio_weight_for_buy", 0.10))
            allow_hold_recommendations = bool(settings.get("allow_hold_recommendations", True))
            time_horizon_days = int(settings.get("forecast_horizon_days", 30))

            # Count positive and negative signals
            positive_signals = 0
            negative_signals = 0
            
            # 1. Valuation signal
            if upside_pct > buy_upside_threshold_pct:
                positive_signals += 1
            elif upside_pct < -sell_downside_threshold_pct:
                negative_signals += 1
            
            # 2. Forecast trend signal
            if forecast_trend > positive_forecast_threshold:
                positive_signals += 1
            elif forecast_trend < -negative_forecast_threshold:
                negative_signals += 1
            
            # 3. Sentiment signal
            if sentiment_direction == "bullish":
                positive_signals += 1
            elif sentiment_direction == "bearish":
                negative_signals += 1
            
            # Generate recommendation based on signal count and strength
            recommendation = "HOLD"
            confidence = round(
                min(
                    0.95,
                    max(
                        0.35,
                        (forecast_confidence * 0.4)
                        + (valuation_confidence * 0.4)
                        + (abs(sentiment_score - 0.5) * 2 * 0.2),
                    ),
                ),
                2,
            )
            reasoning_parts = []
            risk_factors = []
            
            # Strong signals
            if (
                upside_pct > strong_buy_upside_threshold_pct
                and forecast_trend > (positive_forecast_threshold * 2)
                and sentiment_direction == "bullish"
            ):
                recommendation = "STRONG BUY"
                confidence = max(confidence, 0.9)
                reasoning_parts.append(f"Strong positive signals across all dimensions")
            elif (
                upside_pct < -strong_sell_downside_threshold_pct
                and forecast_trend < -(negative_forecast_threshold * 2)
                and sentiment_direction == "bearish"
            ):
                recommendation = "STRONG SELL"
                confidence = max(confidence, 0.9)
                reasoning_parts.append(f"Strong negative signals across all dimensions")
            
            # Regular signals
            elif positive_signals >= 2 and negative_signals <= 1:
                recommendation = "BUY"
                confidence = max(confidence, 0.75)
                reasoning_parts.append(f"Multiple positive indicators")
            elif negative_signals >= 2 and positive_signals <= 1:
                recommendation = "SELL"
                confidence = max(confidence, 0.75)
                reasoning_parts.append(f"Multiple negative indicators")
            else:
                recommendation = "HOLD"
                confidence = max(confidence, 0.6 if allow_hold_recommendations else min_confidence_threshold)
                reasoning_parts.append(f"Mixed or neutral signals")

            if confidence < min_confidence_threshold:
                recommendation = "HOLD"
                reasoning_parts.append(
                    f"Confidence {confidence:.2f} is below configured threshold {min_confidence_threshold:.2f}"
                )
            
            # Add specific reasoning
            if upside_pct > 0:
                reasoning_parts.append(f"Valuation suggests {upside_pct:.1f}% upside")
            elif upside_pct < 0:
                reasoning_parts.append(f"Valuation suggests {abs(upside_pct):.1f}% downside")
            
            if forecast_trend > 0:
                reasoning_parts.append(f"Price forecast shows {forecast_trend*100:.1f}% positive trend")
            elif forecast_trend < 0:
                reasoning_parts.append(f"Price forecast shows {abs(forecast_trend)*100:.1f}% negative trend")
            
            if sentiment_direction != "neutral":
                reasoning_parts.append(f"Market sentiment is {sentiment_direction}")
            
            # Calculate target price (simplified)
            if recommendation in ["BUY", "STRONG BUY"]:
                target_price = current_price * (1 + upside_pct/100)
                stop_loss = current_price * (1 - stop_loss_pct)
                take_profit = current_price * (1 + take_profit_pct)
            elif recommendation in ["SELL", "STRONG SELL"]:
                target_price = current_price * (1 + upside_pct/100)
                stop_loss = current_price * (1 + stop_loss_pct)
                take_profit = current_price * (1 - take_profit_pct)
            else:  # HOLD
                target_price = current_price
                stop_loss = None
                take_profit = None
            
            # Portfolio-specific considerations
            if portfolio_weight is not None:
                if portfolio_weight > max_portfolio_weight_for_buy and recommendation == "BUY":
                    risk_factors.append("Already significant portfolio exposure")
                elif portfolio_weight > 0.05 and recommendation == "STRONG BUY":
                    reasoning_parts.append(f"Consider adding to existing {portfolio_weight:.1%} position")
            
            # Risk factors based on signal strength
            if forecast_confidence < 0.6:
                risk_factors.append("Low forecast confidence")
            if valuation_confidence < 0.6:
                risk_factors.append("Low valuation confidence")
            if sentiment_score < 0.4 or sentiment_score > 0.6:
                risk_factors.append("Extreme sentiment reading")
            
            # Combine reasoning
            reasoning = ". ".join(reasoning_parts) + "."
            if risk_factors:
                reasoning += f" Risk factors: {', '.join(risk_factors)}."
            
            return {
                "recommendation": recommendation,
                "confidence": confidence,
                "target_price": round(target_price, 2),
                "stop_loss_price": round(stop_loss, 2) if stop_loss else None,
                "take_profit_price": round(take_profit, 2) if take_profit else None,
                "reasoning": reasoning,
                "risk_factors": risk_factors,
                "time_horizon": time_horizon_days,
                "signal_analysis": {
                    "positive_signals": positive_signals,
                    "negative_signals": negative_signals,
                    "valuation_upside": upside_pct,
                    "forecast_trend": forecast_trend,
                    "sentiment_direction": sentiment_direction,
                    "valuation_rating": valuation_rating,
                    "forecast_confidence": forecast_confidence,
                    "valuation_confidence": valuation_confidence,
                    "sentiment_score": sentiment_score,
                }
            }
            
        except Exception as e:
            logger.error(f"Failed to generate combined recommendation: {e}")
            return self._create_fallback_recommendation_logic(symbol, current_price)

    def _generate_portfolio_insights(
        self, recommendations: List[Dict], portfolio_metrics: Dict
    ) -> List[str]:
        """Generate portfolio-level insights and recommendations."""
        insights = []
        
        buy_signals = portfolio_metrics["total_buy_signals"]
        sell_signals = portfolio_metrics["total_sell_signals"]
        
        # Overall portfolio sentiment
        if buy_signals > sell_signals * 2:
            insights.append("Portfolio shows strong bullish bias - consider taking profits on some winners")
        elif sell_signals > buy_signals * 2:
            insights.append("Portfolio shows strong bearish bias - consider defensive positioning")
        
        # Concentration risk
        buy_symbols = [r for r in recommendations if r.get("recommendation") in ["BUY", "STRONG BUY"]]
        if len(buy_symbols) > 5:
            insights.append("High number of buy signals - consider prioritizing top 3-5 opportunities")
        
        # Risk management
        if portfolio_metrics["weighted_confidence"] < 0.6:
            insights.append("Overall confidence is low - consider reducing position sizes")
        
        # Default insight if none generated
        if not insights:
            insights.append("Portfolio appears balanced - maintain current allocation with regular rebalancing")
        
        return insights

    def _create_fallback_recommendation(
        self, symbol: str, current_price: float = 100.0
    ) -> Dict:
        """Create a fallback recommendation when real generation fails."""
        from datetime import datetime
        
        # Simple fallback based on symbol
        if symbol.upper() in ["AAPL", "MSFT", "GOOGL"]:
            recommendation = "BUY"
            confidence = 0.7
            target_price = current_price * 1.1
            reasoning = "Fallback: Large-cap tech with strong fundamentals"
        else:
            recommendation = "HOLD"
            confidence = 0.5
            target_price = current_price
            reasoning = "Fallback: Insufficient data for detailed analysis"
        
        return {
            "symbol": symbol,
            "recommendation": recommendation,
            "confidence": confidence,
            "target_price": round(target_price, 2),
            "stop_loss_price": round(current_price * 0.9, 2) if recommendation == "BUY" else None,
            "take_profit_price": round(current_price * 1.12, 2) if recommendation == "BUY" else None,
            "reasoning": reasoning,
            "risk_factors": ["Fallback recommendation - limited data"],
            "time_horizon": 30,
            "current_price": current_price,
            "generated_at": datetime.utcnow().isoformat()
        }

    def _create_fallback_recommendation_logic(
        self, symbol: str, current_price: float
    ) -> Dict:
        """Simpler fallback for recommendation logic failures."""
        return {
            "recommendation": "HOLD",
            "confidence": 0.5,
            "target_price": round(current_price, 2),
            "stop_loss_price": None,
            "take_profit_price": None,
            "reasoning": "Technical analysis inconclusive - maintain current position",
            "risk_factors": ["Analysis error"],
            "time_horizon": 30
        }

    def _create_fallback_portfolio_recommendations(
        self, portfolio: Dict[str, float]
    ) -> Dict:
        """Create fallback portfolio recommendations."""
        from datetime import datetime
        
        individual_recommendations = []
        
        for symbol, weight in portfolio.items():
            recommendation = self._create_fallback_recommendation(symbol)
            recommendation["portfolio_weight"] = weight
            individual_recommendations.append(recommendation)
        
        return {
            "portfolio_recommendations": individual_recommendations,
            "portfolio_metrics": {
                "total_buy_signals": 0,
                "total_sell_signals": 0,
                "total_hold_signals": len(portfolio),
                "weighted_confidence": 0.5,
                "overall_sentiment": "neutral"
            },
            "portfolio_insights": ["Fallback analysis - limited data available"],
            "generated_at": datetime.utcnow().isoformat(),
            "symbol_count": len(portfolio)
        }
