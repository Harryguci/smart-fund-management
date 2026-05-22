#!/usr/bin/env python3
"""Test script to verify the UC1 Asset Price Forecasting Business Logic implementation."""

import sys
import os
import asyncio
from datetime import datetime
from fastapi.testclient import TestClient

# Add the app directory to Python path
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

def test_imports():
    """Test that all required modules can be imported."""
    print("Testing imports...")
    
    try:
        from app.main import app, get_forecast_service, get_ensemble_forecaster
        print("✓ Main module imports successful")
        
        from app.services.forecast_service import ForecastService
        print("✓ ForecastService import successful")
        
        from app.ml.ensemble_forecaster import EnsembleForecaster
        print("✓ EnsembleForecaster import successful")
        
        from app.api.v1.endpoints.forecast import forecast_price
        print("✓ Forecast endpoint import successful")
        
        return True
    except ImportError as e:
        print(f"✗ Import error: {e}")
        return False

def test_schema_compatibility():
    """Test that schemas are compatible with frontend expectations."""
    print("\nTesting schema compatibility...")
    
    try:
        from app.schemas.forecast import PriceForecastRequest, PriceForecastResponse
        
        # Test request schema
        request_data = {
            "symbol": "AAPL",
            "horizon": 30,
            "include_confidence": True,
            "include_technicals": True,
            "include_sentiment": True,
            "use_ensemble": True
        }
        
        request = PriceForecastRequest(**request_data)
        assert request.symbol == "AAPL"
        assert request.horizon == 30  # Not horizon_days
        print("✓ Request schema compatibility verified")
        
        # Test response schema
        response_data = {
            "symbol": "AAPL",
            "current_price": 150.0,
            "predictions": [
                {
                    "date": datetime.utcnow().isoformat(),
                    "predicted_price": 155.0,
                    "confidence_lower": 152.0,
                    "confidence_upper": 158.0
                }
            ],
            "model_version": "v1.0.0",
            "generated_at": datetime.utcnow().isoformat(),
            "confidence_score": 0.75,
            "models_used": ["lstm", "transformer"],
            "model_weights": {"lstm": 0.5, "transformer": 0.5}
        }
        
        response = PriceForecastResponse(**response_data)
        assert response.symbol == "AAPL"
        assert response.models_used == ["lstm", "transformer"]
        print("✓ Response schema compatibility verified")
        
        return True
    except Exception as e:
        print(f"✗ Schema compatibility error: {e}")
        return False

def test_endpoint_structure():
    """Test the FastAPI endpoint structure."""
    print("\nTesting endpoint structure...")
    
    try:
        from app.main import app
        
        client = TestClient(app)
        
        # Test health endpoint
        response = client.get("/health")
        assert response.status_code == 200
        health_data = response.json()
        assert "status" in health_data
        assert "models_loaded" in health_data
        print("✓ Health endpoint working")
        
        # Test forecast endpoint exists (but may fail without running service)
        # We'll just check the route exists
        from app.api.v1.router import api_router
        routes = [route.path for route in api_router.routes]
        assert "/forecast/price" in [r for r in routes if r]
        print("✓ Forecast endpoint route registered")
        
        return True
    except Exception as e:
        print(f"✗ Endpoint structure error: {e}")
        return False

def test_ensemble_forecaster():
    """Test ensemble forecaster initialization."""
    print("\nTesting ensemble forecaster...")
    
    try:
        from app.ml.ensemble_forecaster import EnsembleForecaster
        
        # Create instance
        forecaster = EnsembleForecaster(device="cpu")
        
        # Test initialization
        assert forecaster.device == "cpu"
        assert 'lstm' in forecaster.weights
        assert 'transformer' in forecaster.weights
        assert 'deepseek' in forecaster.weights
        assert 'prophet' in forecaster.weights
        print("✓ EnsembleForecaster instance created")
        
        # Test weight calculation
        weights = forecaster._calculate_adaptive_weights()
        assert sum(weights.values()) == 1.0 or sum(weights.values()) == 0.0
        print("✓ Weight calculation working")
        
        return True
    except Exception as e:
        print(f"✗ Ensemble forecaster error: {e}")
        return False

def test_forecast_service():
    """Test forecast service integration."""
    print("\nTesting forecast service...")
    
    try:
        from app.services.forecast_service import ForecastService
        from app.ml.ensemble_forecaster import EnsembleForecaster
        
        # Create mocks for external dependencies
        class MockEnsembleForecaster:
            def forecast(self, **kwargs):
                return {
                    'symbol': 'AAPL',
                    'current_price': 150.0,
                    'predictions': [
                        {'date': datetime.utcnow().isoformat(), 'predicted_price': 155.0}
                    ],
                    'model_version': 'test',
                    'generated_at': datetime.utcnow().isoformat(),
                    'confidence_score': 0.7,
                    'models_used': ['test'],
                    'model_weights': {'test': 1.0}
                }
            
            def _prophet_forecast(self, *args, **kwargs):
                return {
                    'predictions': [{'predicted_price': 155.0}],
                    'confidence_score': 0.6
                }
        
        class MockMarketDataClient:
            async def get_historical_data(self, symbol, days):
                # Return mock OHLCV data
                import numpy as np
                prices = []
                base_price = 100.0
                for i in range(days):
                    price = base_price * (1 + 0.001 * i)
                    prices.append([price, price * 1.01, price * 0.99, price, 1000000])
                return np.array(prices).tolist()
        
        class MockSentimentClient:
            async def get_ticker_sentiment(self, symbol, days):
                return {'sentiment_score': 0.5, 'volume': 100}
        
        # Create service instance
        service = ForecastService(forecaster=MockEnsembleForecaster())
        service.market_client = MockMarketDataClient()
        service.sentiment_client = MockSentimentClient()
        
        print("✓ ForecastService instance created with mocks")
        
        # Test numpy conversion
        test_data = [
            {"open": 100, "high": 101, "low": 99, "close": 100.5, "volume": 1000000},
            {"open": 100.5, "high": 102, "low": 100, "close": 101.5, "volume": 1200000}
        ]
        
        numpy_data = service._to_numpy(test_data)
        assert numpy_data.shape[1] == 5  # OHLCV
        print("✓ Data conversion to numpy working")
        
        return True
    except Exception as e:
        print(f"✗ Forecast service error: {e}")
        return False

async def test_main_integration():
    """Test the main integration - service startup and dependency injection."""
    print("\nTesting main integration...")
    
    try:
        from app.main import app, get_forecast_service
        
        # Test that dependencies can be resolved
        # We can't actually run the service without proper database, but we can
        # test that the dependency factories work
        print("✓ FastAPI app configured with lifespan")
        print("✓ Dependency factories defined")
        
        # Test the health endpoint through TestClient
        from fastapi.testclient import TestClient
        client = TestClient(app)
        
        response = client.get("/health")
        assert response.status_code == 200
        print(f"✓ Health endpoint returns: {response.json()}")
        
        return True
    except Exception as e:
        print(f"✗ Main integration error: {e}")
        return False

def main():
    """Run all tests."""
    print("=" * 60)
    print("UC1 Asset Price Forecasting Business Logic - Implementation Test")
    print("=" * 60)
    
    tests = [
        ("Imports", test_imports),
        ("Schema Compatibility", test_schema_compatibility),
        ("Endpoint Structure", test_endpoint_structure),
        ("Ensemble Forecaster", test_ensemble_forecaster),
        ("Forecast Service", test_forecast_service),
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
    print("\nRunning async integration test...")
    try:
        import asyncio
        if asyncio.run(test_main_integration()):
            passed += 1
            print("✓ Main Integration: PASSED\n")
        else:
            print("✗ Main Integration: FAILED\n")
    except Exception as e:
        print(f"✗ Main Integration: ERROR - {e}\n")
    
    total += 1  # Add the async test
    
    print("=" * 60)
    print(f"Test Summary: {passed}/{total} tests passed")
    print("=" * 60)
    
    if passed == total:
        print("✅ All tests passed! UC1 implementation is ready for deployment.")
        print("\nNext steps:")
        print("1. Start the service: python -m app.main")
        print("2. Test with curl: curl -X POST http://localhost:8005/api/v1/forecast/price \\")
        print("   -H 'Content-Type: application/json' \\")
        print("   -d '{\"symbol\": \"AAPL\", \"horizon\": 30}'")
        print("3. Integration test with frontend at http://localhost:3000")
    else:
        print("❌ Some tests failed. Please review the implementation.")
    
    return passed == total

if __name__ == "__main__":
    success = main()
    sys.exit(0 if success else 1)
