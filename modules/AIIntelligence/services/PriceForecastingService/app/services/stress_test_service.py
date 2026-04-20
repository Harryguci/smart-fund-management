"""Stress test service for simulating portfolio risk scenarios."""

from typing import Dict, List, Optional
from datetime import datetime
import logging
import numpy as np

from app.integrations.market_data_client import MarketDataClient
from app.integrations.rag_client import RAGClient

logger = logging.getLogger(__name__)


class StressTestService:
    """Service for running portfolio stress tests."""

    def __init__(self, market_client: MarketDataClient, rag_client: RAGClient):
        self.market_client = market_client
        self.rag_client = rag_client

    async def run_stress_test(
        self,
        portfolio_holdings: List[Dict],
        scenarios: Optional[List[Dict]] = None,
        include_var: bool = True
    ) -> Dict:
        """
        Run stress test on a portfolio.
        
        Args:
            portfolio_holdings: List of portfolio holdings with symbol, quantity, avgCost
            scenarios: Optional list of stress test scenarios
            include_var: Whether to calculate Value at Risk
            
        Returns:
            Dictionary with stress test results
        """
        try:
            logger.info(f"Running stress test on portfolio with {len(portfolio_holdings)} holdings")
            
            # 1. Calculate current portfolio value
            logger.info("Calculating current portfolio value")
            current_value, holdings_data = await self._calculate_portfolio_value(portfolio_holdings)
            
            # 2. Get default scenarios if not provided
            if not scenarios:
                scenarios = self._get_default_scenarios()
            
            # 3. Run each scenario
            scenario_results = []
            for scenario in scenarios:
                logger.info(f"Running scenario: {scenario.get('name', 'unknown')}")
                scenario_result = await self._run_single_scenario(
                    holdings_data, current_value, scenario
                )
                scenario_results.append(scenario_result)
            
            # 4. Calculate overall portfolio metrics
            logger.info("Calculating overall portfolio metrics")
            total_risk_exposure = self._calculate_total_risk_exposure(scenario_results)
            
            # 5. Generate recommendations
            recommendations = self._generate_risk_recommendations(
                scenario_results, total_risk_exposure
            )
            
            # 6. Compile final results
            result = {
                "scenarios": scenario_results,
                "current_portfolio_value": round(current_value, 2),
                "total_risk_exposure": round(total_risk_exposure, 2),
                "recommendations": recommendations,
                "generated_at": datetime.utcnow().isoformat(),
                "holdings_count": len(portfolio_holdings),
                "scenarios_count": len(scenarios)
            }
            
            # 7. Add VaR if requested
            if include_var:
                var_95 = self._calculate_var_95(scenario_results)
                result["var_95"] = round(var_95, 2)
            
            logger.info(f"Stress test completed: {len(scenario_results)} scenarios analyzed")
            return result
            
        except Exception as e:
            logger.error(f"Failed to run stress test: {e}", exc_info=True)
            return self._create_fallback_stress_test(portfolio_holdings)

    async def _calculate_portfolio_value(
        self, portfolio_holdings: List[Dict]
    ) -> tuple[float, List[Dict]]:
        """Calculate current value of portfolio holdings."""
        holdings_data = []
        total_value = 0.0
        
        for holding in portfolio_holdings:
            try:
                symbol = holding.get("symbol", "")
                quantity = holding.get("quantity", 0)
                avg_cost = holding.get("avgCost", 0)
                
                # Get current price
                current_price = await self._get_current_price(symbol)
                
                # Calculate holding value
                current_value = current_price * quantity
                cost_basis = avg_cost * quantity
                unrealized_pnl = current_value - cost_basis
                pnl_percent = (unrealized_pnl / cost_basis * 100) if cost_basis > 0 else 0
                
                # Get beta for risk calculation
                beta = await self._get_stock_beta(symbol)
                
                holding_data = {
                    "symbol": symbol,
                    "quantity": quantity,
                    "avg_cost": avg_cost,
                    "current_price": current_price,
                    "current_value": current_value,
                    "cost_basis": cost_basis,
                    "unrealized_pnl": unrealized_pnl,
                    "pnl_percent": pnl_percent,
                    "beta": beta,
                    "weight": 0.0  # Will be calculated after total value
                }
                
                holdings_data.append(holding_data)
                total_value += current_value
                
            except Exception as e:
                logger.warning(f"Failed to process holding {holding.get('symbol')}: {e}")
                # Add placeholder with defaults
                holding_data = {
                    "symbol": holding.get("symbol", ""),
                    "quantity": holding.get("quantity", 0),
                    "avg_cost": holding.get("avgCost", 0),
                    "current_price": 100.0,
                    "current_value": 100.0 * holding.get("quantity", 0),
                    "cost_basis": holding.get("avgCost", 0) * holding.get("quantity", 0),
                    "unrealized_pnl": 0.0,
                    "pnl_percent": 0.0,
                    "beta": 1.0,
                    "weight": 0.0
                }
                holdings_data.append(holding_data)
                total_value += holding_data["current_value"]
        
        # Calculate weights
        for holding in holdings_data:
            if total_value > 0:
                holding["weight"] = holding["current_value"] / total_value
        
        return total_value, holdings_data

    async def _run_single_scenario(
        self, holdings_data: List[Dict], current_value: float, scenario: Dict
    ) -> Dict:
        """Run a single stress test scenario."""
        try:
            scenario_name = scenario.get("name", "Unnamed Scenario")
            market_shock = scenario.get("marketShock", 0.0)  # e.g., -0.3 for -30%
            sector_shocks = scenario.get("sectorShocks", {})
            
            logger.info(f"Running scenario '{scenario_name}' with market shock: {market_shock*100:.1f}%")
            
            # Calculate impact per holding
            holdings_impact = []
            scenario_value_after = 0.0
            
            for holding in holdings_data:
                symbol = holding["symbol"]
                current_holding_value = holding["current_value"]
                beta = holding["beta"]
                
                # Apply sector-specific shock if available, otherwise market shock
                sector_shock = self._get_sector_shock(symbol, sector_shocks)
                effective_shock = sector_shock if sector_shock is not None else market_shock
                
                # Calculate impact: Value * Shock * Beta
                # Beta amplifies/reduces market movements
                impact_multiplier = effective_shock * beta
                holding_value_after = current_holding_value * (1 + impact_multiplier)
                
                # Ensure value doesn't go negative
                holding_value_after = max(holding_value_after, 0)
                
                holding_loss = holding_value_after - current_holding_value
                holding_loss_percent = (holding_loss / current_holding_value * 100) if current_holding_value > 0 else 0
                
                holdings_impact.append({
                    "symbol": symbol,
                    "value_before": round(current_holding_value, 2),
                    "value_after": round(holding_value_after, 2),
                    "loss": round(holding_loss, 2),
                    "loss_percent": round(holding_loss_percent, 2),
                    "beta": round(beta, 2),
                    "effective_shock": round(effective_shock * 100, 1)
                })
                
                scenario_value_after += holding_value_after
            
            # Calculate portfolio-level metrics
            portfolio_loss = scenario_value_after - current_value
            portfolio_loss_percent = (portfolio_loss / current_value * 100) if current_value > 0 else 0
            
            # Calculate worst-case loss (maximum individual holding loss)
            worst_case_loss = 0.0
            for impact in holdings_impact:
                if impact["loss"] < worst_case_loss:  # More negative = worse
                    worst_case_loss = impact["loss"]
            
            return {
                "scenario_name": scenario_name,
                "portfolio_value_before": round(current_value, 2),
                "portfolio_value_after": round(scenario_value_after, 2),
                "loss": round(portfolio_loss, 2),
                "loss_percent": round(portfolio_loss_percent, 2),
                "worst_case_loss": round(worst_case_loss, 2),
                "market_shock": round(market_shock * 100, 1),  # Convert to percentage
                "holdings_impact": holdings_impact,
                "description": scenario.get("description", "")
            }
            
        except Exception as e:
            logger.error(f"Failed to run scenario {scenario.get('name')}: {e}")
            return self._create_fallback_scenario_result(holdings_data, current_value, scenario)

    def _get_default_scenarios(self) -> List[Dict]:
        """Get default stress test scenarios."""
        return [
            {
                "name": "Market Crash",
                "description": "Simulates a 30% market decline across all sectors",
                "marketShock": -0.30,  # -30%
                "sectorShocks": {
                    "Technology": -0.35,  # Tech hit harder
                    "Financials": -0.40,  # Financials hit hardest
                    "Consumer": -0.25,  # Consumer staples more resilient
                    "Healthcare": -0.20,  # Healthcare relatively stable
                    "Energy": -0.30  # Energy follows market
                }
            },
            {
                "name": "Inflation Shock",
                "description": "Simulates impact of 5%+ inflation on portfolio",
                "marketShock": -0.15,  # -15%
                "sectorShocks": {
                    "Technology": -0.20,  # Tech sensitive to rates
                    "Financials": -0.10,  # Banks may benefit from higher rates
                    "Consumer": -0.25,  # Consumer discretionary hurt
                    "Healthcare": -0.10,  # Healthcare stable
                    "Energy": 0.10  # Energy may benefit from inflation
                }
            },
            {
                "name": "Sector Rotation",
                "description": "Simulates sector-specific downturn with tech leading decline",
                "marketShock": -0.10,  # -10% overall
                "sectorShocks": {
                    "Technology": -0.25,  # Tech down 25%
                    "Financials": -0.05,  # Financials slightly down
                    "Consumer": -0.15,  # Consumer down 15%
                    "Healthcare": 0.05,  # Healthcare up 5% (defensive)
                    "Energy": -0.10  # Energy down 10%
                }
            },
            {
                "name": "Interest Rate Hike",
                "description": "Simulates impact of sudden 2% interest rate increase",
                "marketShock": -0.20,  # -20%
                "sectorShocks": {
                    "Technology": -0.25,  # Tech highly sensitive to rates
                    "Financials": 0.05,  # Banks benefit from higher rates
                    "Consumer": -0.15,  # Consumer hurt by reduced spending
                    "Healthcare": -0.10,  # Healthcare somewhat sensitive
                    "Energy": -0.15  # Energy sensitive to economic slowdown
                }
            }
        ]

    async def _get_current_price(self, symbol: str) -> float:
        """Get current market price for a symbol."""
        try:
            quote_data = await self.market_client.get_latest_quote(symbol)
            return float(quote_data.get("lastPrice", 100.0))
        except Exception as e:
            logger.warning(f"Failed to get current price for {symbol}: {e}")
            return 100.0

    async def _get_stock_beta(self, symbol: str) -> float:
        """Get beta coefficient for a stock (market sensitivity)."""
        try:
            # Try to get beta from RAG service (financial documents)
            metrics = await self.rag_client.get_financial_metrics(symbol, ["beta"])
            if "beta" in metrics and metrics["beta"] is not None:
                beta = float(metrics["beta"])
                logger.info(f"Got beta for {symbol}: {beta}")
                return beta
        except Exception as e:
            logger.warning(f"Failed to get beta from RAG for {symbol}: {e}")
        
        # Default betas based on symbol/sector
        tech_symbols = ["AAPL", "MSFT", "GOOGL", "AMZN", "TSLA", "NVDA"]
        finance_symbols = ["JPM", "BAC", "WFC", "GS", "MS"]
        consumer_symbols = ["PG", "KO", "PEP", "WMT", "MCD"]
        healthcare_symbols = ["JNJ", "PFE", "MRK", "UNH"]
        energy_symbols = ["XOM", "CVX", "COP", "SLB"]
        
        if symbol.upper() in tech_symbols:
            return 1.3  # Tech stocks are typically high beta
        elif symbol.upper() in finance_symbols:
            return 1.1  # Financials are moderately high beta
        elif symbol.upper() in consumer_symbols:
            return 0.7  # Consumer staples are low beta (defensive)
        elif symbol.upper() in healthcare_symbols:
            return 0.6  # Healthcare is defensive
        elif symbol.upper() in energy_symbols:
            return 1.2  # Energy is cyclical and high beta
        else:
            return 1.0  # Market average

    def _get_sector_shock(self, symbol: str, sector_shocks: Dict) -> Optional[float]:
        """Get sector-specific shock for a symbol."""
        # Simplified sector mapping - in production, this would use a sector database
        tech_symbols = ["AAPL", "MSFT", "GOOGL", "AMZN", "TSLA", "NVDA", "META", "INTC"]
        finance_symbols = ["JPM", "BAC", "WFC", "GS", "MS", "C", "AXP"]
        consumer_symbols = ["PG", "KO", "PEP", "WMT", "MCD", "SBUX", "NKE"]
        healthcare_symbols = ["JNJ", "PFE", "MRK", "UNH", "ABT", "TMO", "LLY"]
        energy_symbols = ["XOM", "CVX", "COP", "SLB", "EOG", "MPC"]
        
        symbol_upper = symbol.upper()
        
        if symbol_upper in tech_symbols:
            sector = "Technology"
        elif symbol_upper in finance_symbols:
            sector = "Financials"
        elif symbol_upper in consumer_symbols:
            sector = "Consumer"
        elif symbol_upper in healthcare_symbols:
            sector = "Healthcare"
        elif symbol_upper in energy_symbols:
            sector = "Energy"
        else:
            return None  # Use market shock
        
        return sector_shocks.get(sector)

    def _calculate_total_risk_exposure(self, scenario_results: List[Dict]) -> float:
        """Calculate total risk exposure across all scenarios."""
        if not scenario_results:
            return 0.0
        
        # Use average loss across scenarios as risk exposure
        total_loss = 0.0
        for result in scenario_results:
            total_loss += abs(result.get("loss", 0.0))
        
        return total_loss / len(scenario_results)

    def _calculate_var_95(self, scenario_results: List[Dict]) -> float:
        """Calculate Value at Risk at 95% confidence level."""
        if not scenario_results:
            return 0.0
        
        # Collect all loss percentages
        loss_percentages = [result.get("loss_percent", 0.0) for result in scenario_results]
        
        if not loss_percentages:
            return 0.0
        
        # Sort losses (most negative first)
        sorted_losses = sorted(loss_percentages)
        
        # Calculate 95% VaR (5th percentile of losses)
        index_95 = int(len(sorted_losses) * 0.05)
        if index_95 < len(sorted_losses):
            var_95 = sorted_losses[index_95]
        else:
            var_95 = sorted_losses[-1] if sorted_losses else 0.0
        
        return var_95

    def _generate_risk_recommendations(
        self, scenario_results: List[Dict], total_risk_exposure: float
    ) -> List[str]:
        """Generate risk mitigation recommendations."""
        recommendations = []
        
        if not scenario_results:
            recommendations.append("No stress test results available")
            return recommendations
        
        # Find worst-case scenario
        worst_scenario = min(scenario_results, key=lambda x: x.get("loss_percent", 0))
        worst_loss = worst_scenario.get("loss_percent", 0)
        
        # Generate recommendations based on risk level
        if worst_loss < -20:  # Very high risk
            recommendations.append(f"Extreme risk exposure detected: portfolio could lose {abs(worst_loss):.1f}% in {worst_scenario.get('scenario_name')}")
            recommendations.append("Consider reducing portfolio beta through defensive sectors")
            recommendations.append("Implement strict stop-loss orders on high-beta positions")
            recommendations.append("Increase cash position to at least 20% for buying opportunities")
        elif worst_loss < -10:  # High risk
            recommendations.append(f"High risk exposure: potential loss of {abs(worst_loss):.1f}% in adverse scenarios")
            recommendations.append("Review concentration in high-beta sectors")
            recommendations.append("Consider adding hedge positions or protective puts")
            recommendations.append("Rebalance towards defensive sectors (healthcare, consumer staples)")
        elif worst_loss < -5:  # Moderate risk
            recommendations.append(f"Moderate risk exposure: typical market stress would cause {abs(worst_loss):.1f}% loss")
            recommendations.append("Maintain current diversification strategy")
            recommendations.append("Consider gradual profit-taking on extended positions")
            recommendations.append("Ensure portfolio aligns with risk tolerance")
        else:  # Low risk
            recommendations.append(f"Low risk exposure: portfolio appears resilient to stress scenarios")
            recommendations.append("Current defensive positioning is appropriate")
            recommendations.append("Consider adding selective growth exposure if risk tolerance allows")
        
        # Portfolio-specific recommendations
        all_holdings = []
        for scenario in scenario_results:
            for holding in scenario.get("holdings_impact", []):
                if holding.get("loss_percent", 0) < -15:  # Highly vulnerable holdings
                    symbol = holding.get("symbol", "")
                    if symbol not in all_holdings:
                        all_holdings.append(symbol)
        
        if all_holdings:
            recommendations.append(f"Monitor high-risk holdings: {', '.join(all_holdings[:3])}")
        
        # Risk management general advice
        recommendations.append("Regularly review and rebalance portfolio (quarterly recommended)")
        recommendations.append("Consider dollar-cost averaging for new positions")
        recommendations.append("Maintain emergency fund separate from investment portfolio")
        
        return recommendations

    def _create_fallback_stress_test(self, portfolio_holdings: List[Dict]) -> Dict:
        """Create fallback stress test results."""
        from datetime import datetime
        
        # Simple fallback calculation
        total_value = sum(h.get("quantity", 0) * h.get("avgCost", 100) for h in portfolio_holdings)
        
        scenarios = [
            {
                "scenario_name": "Market Stress Fallback",
                "portfolio_value_before": round(total_value, 2),
                "portfolio_value_after": round(total_value * 0.85, 2),  # 15% loss
                "loss": round(total_value * -0.15, 2),
                "loss_percent": -15.0,
                "worst_case_loss": round(total_value * -0.20, 2),
                "market_shock": -20.0,
                "holdings_impact": [],
                "description": "Fallback analysis using conservative assumptions"
            }
        ]
        
        return {
            "scenarios": scenarios,
            "current_portfolio_value": round(total_value, 2),
            "total_risk_exposure": round(total_value * 0.15, 2),
            "recommendations": [
                "Fallback analysis - limited data available",
                "Consider running full stress test when services are available"
            ],
            "generated_at": datetime.utcnow().isoformat(),
            "holdings_count": len(portfolio_holdings),
            "scenarios_count": 1
        }

    def _create_fallback_scenario_result(
        self, holdings_data: List[Dict], current_value: float, scenario: Dict
    ) -> Dict:
        """Create fallback scenario result."""
        return {
            "scenario_name": scenario.get("name", "Fallback Scenario"),
            "portfolio_value_before": round(current_value, 2),
            "portfolio_value_after": round(current_value * 0.9, 2),  # 10% loss
            "loss": round(current_value * -0.1, 2),
            "loss_percent": -10.0,
            "worst_case_loss": round(current_value * -0.15, 2),
            "market_shock": scenario.get("marketShock", -0.2) * 100,
            "holdings_impact": [],
            "description": "Fallback result - scenario execution failed"
        }