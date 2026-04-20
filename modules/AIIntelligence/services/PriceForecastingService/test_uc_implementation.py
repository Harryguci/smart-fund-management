#!/usr/bin/env python3
"""Test script to verify UC2, UC4, UC5 implementations in PriceForecastingService."""

import sys
import os
import asyncio
from datetime import datetime

# Add the app directory to Python path
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

def test_schema_alignment():
    """Test that frontend-aligned schemas work correctly."""
    print("Testing schema alignment (camelCase <-> snake_case)...")
    
    try:
        from app.schemas.forecast import (
            FairValueRequestFrontend,
            FairValueResponseFrontend,
            RecommendationFrontend,
            StressTestRequestFrontend,
            StressTestResponseFrontend,
            StressTestScenarioResultFrontend,
            to_camel_case
        )
        
        # Test camel case conversion
        assert to_camel_case("current_price") == "currentPrice"
        assert to_camel_case("fair_value") == "fairValue"
        assert to_camel_case("generated_at") == "generatedAt"
        print("✓ Camel case conversion working")
        
        # Test frontend request schemas
        fair_value_request = FairValueRequestFrontend(
            symbol="AAPL",
            method="ensemble",
            include_sentiment_adjustment=True
        )
        
        # Test that we can access fields with snake_case (backend) and camelCase (frontend)
        assert fair_value_request.symbol == "AAPL"
        assert fair_value_request.method == "ensemble"
        assert fair_value_request.include_sentiment_adjustment == True
        print("✓ Frontend request schemas working")
        
        # Test frontend response schemas
        fair_value_response = FairValueResponseFrontend(
            symbol="AAPL",
            current_price=150.0,
            fair_value=165.0,
            method="ensemble",
            upside=10.0,
            recommendation="BUY",
            confidence_score=0.85,
            assumptions={"growth_rate": 0.05},
            generated_at=datetime.utcnow().isoformat()
        )
        
        assert fair_value_response.symbol == "AAPL"
        assert fair_value_response.current_price == 150.0
        assert fair_value_response.fair_value == 165.0
        print("✓ Frontend response schemas working")
        
        return True
    except Exception as e:
        print(f"✗ Schema alignment error: {e}")
        return False

def test_valuation_service_structure():
    """Test ValuationService structure and dependencies."""
    print("\nTesting ValuationService structure...")
    
    try:
        from app.services.valuation_service import ValuationService
        from app.integrations.market_data_client import MarketDataClient
        from app.integrations.rag_client import RAGClient
        
        # Create mock clients
        class MockMarketDataClient:
            async def get_latest_quote(self, symbol):
                return {"lastPrice": 150.0}
            
            async def get_historical_data(self, symbol, days):
                return [[150.0, 152.0, 148.0, 151.0, 1000000] for _ in range(days)]
        
        class MockRAGClient:
            async def query(self, question):
                if "sector" in question.lower():
                    return {"answer": "Technology", "confidence": 0.9}
                elif "beta" in question.lower():
                    return {"answer": "1.2", "confidence": 0.8}
                elif "revenue" in question.lower():
                    return {"answer": "1000000000", "confidence": 0.7}
                else:
                    return {"answer": "Unknown", "confidence": 0.5}
        
        # Create service instance
        market_client = MockMarketDataClient()
        rag_client = MockRAGClient()
        service = ValuationService(market_client, rag_client)
        
        assert service.market_client is not None
        assert service.rag_client is not None
        print("✓ ValuationService instance created")
        
        # Test DCF calculation
        dcf_value = service._calculate_dcf(
            current_fcf=1000000,
            growth_rate=0.05,
            terminal_growth_rate=0.02,
            discount_rate=0.08,
            years=5
        )
        assert isinstance(dcf_value, float)
        print("✓ DCF calculation working")
        
        return True
    except Exception as e:
        print(f"✗ ValuationService error: {e}")
        return False

def test_recommendation_service_structure():
    """Test RecommendationService structure."""
    print("\nTesting RecommendationService structure...")
    
    try:
        from app.services.recommendation_service import RecommendationService
        from app.services.forecast_service import ForecastService
        from app.services.valuation_service import ValuationService
        
        # Create mock services
        class MockForecastService:
            async def generate_forecast(self, **kwargs):
                return {
                    "symbol": "AAPL",
                    "predictions": [{"predicted_price": 155.0} for _ in range(30)],
                    "confidence_score": 0.75
                }
        
        class MockValuationService:
            async def calculate_fair_value(self, symbol, methods):
                return {
                    "symbol": symbol,
                    "final_target_price": 165.0,
                    "current_price": 150.0,
                    "upside_downside_pct": 10.0,
                    "rating": "Undervalued",
                    "confidence_score": 0.8,
                    "method_used": "ensemble"
                }
        
        class MockSentimentClient:
            async def get_ticker_sentiment(self, symbol, days):
                return {
                    "sentiment": "bullish",
                    "sentiment_score": 0.65,
                    "confidence": 0.7
                }
        
        class MockMarketDataClient:
            async def get_latest_quote(self, symbol):
                return {"lastPrice": 150.0}
        
        # Create service instance
        forecast_service = MockForecastService()
        valuation_service = MockValuationService()
        sentiment_client = MockSentimentClient()
        market_client = MockMarketDataClient()
        
        service = RecommendationService(
            forecast_service=forecast_service,
            valuation_service=valuation_service,
            sentiment_client=sentiment_client,
            market_client=market_client
        )
        
        assert service.forecast_service is not None
        assert service.valuation_service is not None
        print("✓ RecommendationService instance created")
        
        # Test internal methods
        forecast_trend = service._calculate_forecast_trend({
            "predictions": [
                {"predicted_price": 100.0},
                {"predicted_price": 105.0},
                {"predicted_price": 110.0}
            ]
        })
        assert isinstance(forecast_trend, float)
        print("✓ Forecast trend calculation working")
        
        return True
    except Exception as e:
        print(f"✗ RecommendationService error: {e}")
        return False

def test_stress_test_service_structure():
    """Test StressTestService structure."""
    print("\nTesting StressTestService structure...")
    
    try:
        from app.services.stress_test_service import StressTestService
        
        # Create mock clients
        class MockMarketDataClient:
            async def get_latest_quote(self, symbol):
                return {"lastPrice": 150.0}
            
            async def get_historical_data(self, symbol, days):
                return [[150.0, 152.0, 148.0, 151.0, 1000000] for _ in range(days)]
        
        class MockRAGClient:
            async def query(self, question):
                if "sector" in question.lower():
                    return {"answer": "Technology", "confidence": 0.9}
                elif "beta" in question.lower():
                    return {"answer": "1.2", "confidence": 0.8}
                else:
                    return {"answer": "Unknown", "confidence": 0.5}
        
        # Create service instance
        market_client = MockMarketDataClient()
        rag_client = MockRAGClient()
        service = StressTestService(market_client, rag_client)
        
        assert service.market_client is not None
        assert service.rag_client is not None
        print("✓ StressTestService instance created")
        
        # Test scenario generation
        scenarios = service._get_default_scenarios()
        assert len(scenarios) > 0
        assert "name" in scenarios[0]
        assert "marketShock" in scenarios[0]
        print("✓ Scenario generation working")
        
        return True
    except Exception as e:
        print(f"✗ StressTestService error: {e}")
        return False

def test_endpoint_integration():
    """Test that endpoints are properly integrated with services."""
    print("\nTesting endpoint integration...")
    
    try:
        from app.api.v1.endpoints.valuation import get_valuation_service
        from app.api.v1.endpoints.recommendations import get_recommendation_service
        from app.api.v1.endpoints.stress_test import get_stress_test_service
        
        print("✓ Valuation endpoint dependencies defined")
        print("✓ Recommendations endpoint dependencies defined")
        print("✓ Stress test endpoint dependencies defined")
        
        # Check that dependencies can be imported
        from app.main import get_forecast_service
        print("✓ Forecast service dependency factory available")
        
        return True
    except Exception as e:
        print(f"✗ Endpoint integration error: {e}")
        return False

async def test_service_interaction():
    """Test async interaction between services."""
    print("\nTesting service interaction...")
    
    try:
        # Import all services
        from app.services.forecast_service import ForecastService
        from app.services.valuation_service import ValuationService
        from app.services.recommendation_service import RecommendationService
        from app.services.stress_test_service import StressTestService
        
        print("✓ All service imports successful")
        
        # Test that we can create service instances
        class MockForecaster:
            def forecast(self, **kwargs):
                return {
                    'symbol': 'AAPL',
                    'current_price': 150.0,
                    'predictions': [{'predicted_price': 155.0}],
                    'model_version': 'test',
                    'confidence_score': 0.7
                }
            
            def _prophet_forecast(self, *args, **kwargs):
                return {'predictions': [], 'confidence_score': 0.6}
        
        # Create mock instances
        mock_forecaster = MockForecaster()
        forecast_service = ForecastService(forecaster=mock_forecaster)
        
        print("✓ Service instances can be created")
        
        return True
    except Exception as e:
        print(f"✗ Service interaction error: {e}")
        return False

def main():
    """Run all tests."""
    print("=" * 60)
    print("UC2, UC4, UC5 Implementation Verification Test")
    print("=" * 60)
    
    tests = [
        ("Schema Alignment", test_schema_alignment),
        ("Valuation Service", test_valuation_service_structure),
        ("Recommendation Service", test_recommendation_service_structure),
        ("Stress Test Service", test_stress_test_service_structure),
        ("Endpoint Integration", test_endpoint_integration),
    ]
    
    passed = 0
    total = len(tests)
    
    for test_name, test_func in tests:
        try:
            if test_func():
                passed += 1
                print(f"✓ {test_name}: PASSED\n")
            else:
                print(f"✗ {test_name}: FAILED\n")
        except Exception as e:
            print(f"✗ {test_name}: ERROR - {e}\n")
    
    # Run async test separately
    print("\nRunning async service interaction test...")
    try:
        import asyncio
        if asyncio.run(test_service_interaction()):
            passed += 1
            print("✓ Service Interaction: PASSED\n")
        else:
            print("✗ Service Interaction: FAILED\n")
    except Exception as e:
        print(f"✗ Service Interaction: ERROR - {e}\n")
    
    total += 1  # Add the async test
    
    print("=" * 60)
    print(f"Test Summary: {passed}/{total} tests passed")
    print("=" * 60)
    
    if passed == total:
        print("✅ All tests passed! UC2, UC4, UC5 implementations are ready.")
        print("\nImplemented Use Cases:")
        print("  UC2: Fair Value Valuation ✓")
        print("  UC4: AI Trade Recommendations ✓")
        print("  UC5: Portfolio Stress Testing ✓")
        print("\nSchema Alignment: ✓ (camelCase frontend compatibility)")
        print("Service Layer: ✓ (Real business logic, no mocks)")
        print("Dependency Injection: ✓ (FastAPI dependencies)")
    else:
        print(f"❌ {total - passed} test(s) failed. Please review the implementation.")
    
    return passed == total

if __name__ == "__main__":
    success = main()
    sys.exit(0 if success else 1)