from datetime import datetime
from typing import Dict, List, Optional
from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.session import get_db
from app.integrations.market_data_client import MarketDataClient
from app.integrations.rag_client import RAGClient
from app.services.stress_test_service import StressTestService
from app.schemas.forecast import (
    StressTestRequest,
    StressTestResponse,
    StressTestRequestFrontend,
    StressTestResponseFrontend,
    StressTestScenarioResultFrontend,
)

router = APIRouter()


async def get_stress_test_service() -> StressTestService:
    """Dependency to get StressTestService instance."""
    market_client = MarketDataClient()
    rag_client = RAGClient()
    return StressTestService(market_client, rag_client)


@router.post("/portfolio", response_model=StressTestResponse)
async def run_stress_test(
    request: StressTestRequest,
    stress_test_service: StressTestService = Depends(get_stress_test_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = None
):
    """
    UC5: Run portfolio stress test scenario.
    
    This endpoint simulates various market scenarios to assess portfolio risk
    and potential impact on NAV.
    """
    try:
        # Convert portfolio dict to holdings format expected by service
        portfolio_holdings = []
        for symbol, weight in request.portfolio.items():
            portfolio_holdings.append({
                "symbol": symbol,
                "quantity": 100,  # Default quantity - in real implementation would come from portfolio service
                "avgCost": 100.0,  # Default average cost
                "weight": weight
            })
        
        # Create scenario from request
        scenario = {
            "name": request.scenario,
            "marketShock": -0.3 if request.scenario == "market_crash" else -0.2,
            "sectorShocks": _get_sector_shocks_for_scenario(request.scenario)
        }
        
        # Use the real stress test service
        stress_test_result = await stress_test_service.run_stress_test(
            portfolio_holdings=portfolio_holdings,
            scenarios=[scenario],
            include_var=True
        )
        
        # Extract results from first scenario
        if stress_test_result.get("scenarios"):
            scenario_result = stress_test_result["scenarios"][0]
            portfolio_impact = scenario_result.get("loss_percent", 0.0)
            worst_case = scenario_result.get("worst_case_loss", 0.0)
            best_case = scenario_result.get("best_case_loss", 0.0)
            var_95 = stress_test_result.get("var_95", portfolio_impact * 1.1)
            
            # Build scenario details
            scenario_details = {
                "description": scenario_result.get("description", f"{request.scenario} scenario"),
                "affected_sectors": _get_affected_sectors(scenario_result),
                "recovery_time_estimate": _estimate_recovery_time(portfolio_impact)
            }
        else:
            # Fallback if no scenarios returned
            portfolio_impact = -10.0
            worst_case = -15.0
            best_case = -5.0
            var_95 = -12.0
            scenario_details = {
                "description": "Generic stress scenario",
                "affected_sectors": ["Various"],
                "recovery_time_estimate": "Unknown"
            }
        
        return StressTestResponse(
            portfolio_impact=portfolio_impact,
            worst_case=worst_case,
            best_case=best_case,
            var_95=var_95,
            scenario_details=scenario_details,
            generated_at=stress_test_result.get("generated_at", datetime.utcnow().isoformat())
        )
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Stress test failed: {str(e)}")


@router.post("/portfolio/frontend", response_model=StressTestResponseFrontend)
async def run_stress_test_frontend(
    request: StressTestRequestFrontend,
    stress_test_service: StressTestService = Depends(get_stress_test_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = None
):
    """
    Frontend-aligned stress test endpoint.
    
    Accepts portfolio holdings in frontend format and returns
    results in camelCase matching TypeScript interfaces.
    """
    try:
        # Use the real stress test service
        stress_test_result = await stress_test_service.run_stress_test(
            portfolio_holdings=request.portfolio_holdings,
            scenarios=request.scenarios if request.scenarios else None,
            include_var=True
        )
        
        # Convert scenario results to frontend format
        scenario_results = []
        for scenario in stress_test_result.get("scenarios", []):
            scenario_results.append(StressTestScenarioResultFrontend(
                scenario_name=scenario.get("scenario_name", "Unknown"),
                portfolio_value_before=scenario.get("portfolio_value_before", 0.0),
                portfolio_value_after=scenario.get("portfolio_value_after", 0.0),
                loss=scenario.get("loss", 0.0),
                loss_percent=scenario.get("loss_percent", 0.0),
                var_95=scenario.get("var_95"),
                worst_case_loss=scenario.get("worst_case_loss"),
                holdings_impact=scenario.get("holdings_impact", [])
            ))
        
        return StressTestResponseFrontend(
            scenarios=scenario_results,
            current_portfolio_value=stress_test_result.get("current_portfolio_value", 0.0),
            total_risk_exposure=stress_test_result.get("total_risk_exposure", 0.0),
            recommendations=stress_test_result.get("recommendations", []),
            generated_at=stress_test_result.get("generated_at", datetime.utcnow().isoformat())
        )
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Stress test failed: {str(e)}")


@router.get("/scenarios")
async def list_scenarios():
    """
    List available stress test scenarios.
    """
    return {
        "scenarios": [
            {
                "id": "market_crash",
                "name": "Market Crash",
                "description": "Simulates a 30% market decline across all sectors"
            },
            {
                "id": "sector_downturn",
                "name": "Sector Downturn",
                "description": "Simulates a 20% decline in specific sectors"
            },
            {
                "id": "inflation",
                "name": "High Inflation",
                "description": "Simulates impact of 5%+ inflation on portfolio"
            },
            {
                "id": "interest_rate_shock",
                "name": "Interest Rate Shock",
                "description": "Simulates sudden 2% interest rate increase"
            }
        ]
    }


@router.post("/custom-scenario")
async def run_custom_stress_test(
    custom_scenario: dict,
    stress_test_service: StressTestService = Depends(get_stress_test_service),
    db: AsyncSession = Depends(get_db),
    tenant_id: Optional[str] = None
):
    """
    Run a custom stress test scenario.
    """
    try:
        # Use the real stress test service with custom scenario
        portfolio_holdings = custom_scenario.get("portfolio_holdings", [])
        scenario = custom_scenario.get("scenario", {})
        
        stress_test_result = await stress_test_service.run_stress_test(
            portfolio_holdings=portfolio_holdings,
            scenarios=[scenario],
            include_var=True
        )
        
        return {
            "message": "Custom stress test scenario completed",
            "result": stress_test_result,
            "scenario": scenario
        }
        
    except Exception as e:
        raise HTTPException(status_code=500, detail=f"Custom stress test failed: {str(e)}")


# Helper functions
def _get_sector_shocks_for_scenario(scenario: str) -> Dict[str, float]:
    """Get sector-specific shock percentages for a given scenario."""
    sector_shocks = {
        "market_crash": {
            "Technology": -0.35,
            "Financials": -0.30,
            "Consumer Discretionary": -0.32,
            "Healthcare": -0.25,
            "Energy": -0.28,
            "Industrials": -0.30,
            "Utilities": -0.20,
            "Real Estate": -0.25,
            "Consumer Staples": -0.22,
            "Materials": -0.28
        },
        "sector_downturn": {
            "Technology": -0.25,
            "Financials": -0.15,
            "Consumer Discretionary": -0.20,
            "Healthcare": -0.10,
            "Energy": -0.15,
            "Industrials": -0.18,
            "Utilities": -0.05,
            "Real Estate": -0.12,
            "Consumer Staples": -0.08,
            "Materials": -0.15
        },
        "inflation": {
            "Technology": -0.10,
            "Financials": -0.15,
            "Consumer Discretionary": -0.12,
            "Healthcare": -0.05,
            "Energy": 0.10,  # Energy often benefits from inflation
            "Industrials": -0.08,
            "Utilities": -0.05,
            "Real Estate": 0.05,  # Real estate can be inflation-protected
            "Consumer Staples": 0.02,  # Consumer staples often do well
            "Materials": 0.08  # Materials benefit from inflation
        },
        "interest_rate_shock": {
            "Technology": -0.15,
            "Financials": -0.10,  # Banks may benefit from higher rates
            "Consumer Discretionary": -0.18,
            "Healthcare": -0.08,
            "Energy": -0.05,
            "Industrials": -0.12,
            "Utilities": -0.20,  # Utilities are rate-sensitive
            "Real Estate": -0.25,  # Real estate is highly rate-sensitive
            "Consumer Staples": -0.05,
            "Materials": -0.10
        }
    }
    
    return sector_shocks.get(scenario, {})


def _get_affected_sectors(scenario_result: Dict) -> List[str]:
    """Extract affected sectors from scenario result."""
    holdings_impact = scenario_result.get("holdings_impact", [])
    
    # Get unique sectors from holdings impact
    sectors = set()
    for holding in holdings_impact:
        sector = holding.get("sector")
        if sector:
            sectors.add(sector)
    
    # If no sectors found, return default based on scenario name
    if not sectors:
        scenario_name = scenario_result.get("scenario_name", "").lower()
        if "market" in scenario_name:
            return ["Technology", "Financials", "Consumer Discretionary"]
        elif "sector" in scenario_name:
            return ["Technology"]
        elif "inflation" in scenario_name:
            return ["Consumer Staples", "Utilities", "Real Estate"]
        elif "interest" in scenario_name:
            return ["Real Estate", "Utilities"]
    
    return list(sectors)


def _estimate_recovery_time(portfolio_impact: float) -> str:
    """Estimate recovery time based on portfolio impact."""
    impact_abs = abs(portfolio_impact)
    
    if impact_abs < 5:
        return "1-3 months"
    elif impact_abs < 10:
        return "3-6 months"
    elif impact_abs < 20:
        return "6-12 months"
    elif impact_abs < 30:
        return "12-18 months"
    else:
        return "18+ months"
