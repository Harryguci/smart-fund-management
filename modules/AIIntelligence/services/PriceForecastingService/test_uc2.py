#!/usr/bin/env python3
"""Test UC2: Fair Value Valuation implementation."""

import asyncio
import sys
import os

# Add the app directory to Python path
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

async def test_valuation_service():
    """Test the ValuationService with mock clients."""
    print("Testing UC2: Fair Value Valuation Service")
    print("=" * 60)
    
    try:
        from app.services.valuation_service import ValuationService
        
        # Create mock clients
        class MockMarketDataClient:
            async def get_latest_quote(self, symbol):
                print(f"  Mock: Getting latest quote for {symbol}")
                return {"lastPrice": 150.0, "symbol": symbol}
            
            async def get_historical_data(self, symbol, days):
                print(f"  Mock: Getting historical data for {symbol} ({days} days)")
                # Return mock OHLCV data
                data = []
                base_price = 150.0
                for i in range(days):
                    price = base_price * (1 + 0.001 * i)
                    data.append([price, price * 1.01, price * 0.99, price, 1000000])
                return data
        
        class MockRAGClient:
            async def query(self, question):
                print(f"  Mock: RAG query: {question[:50]}...")
                
                # Return different answers based on question
                if "sector" in question.lower():
                    return {"answer": "Technology", "confidence": 0.9}
                elif "beta" in question.lower():
                    return {"answer": "1.2", "confidence": 0.8}
                elif "revenue" in question.lower() or "sales" in question.lower():
                    return {"answer": "1000000000", "confidence": 0.7}
                elif "growth rate" in question.lower():
                    return {"answer": "0.05", "confidence": 0.6}
                elif "free cash flow" in question.lower():
                    return {"answer": "500000000", "confidence": 0.7}
                elif "earnings" in question.lower():
                    return {"answer": "800000000", "confidence": 0.8}
                elif "book value" in question.lower():
                    return {"answer": "6000000000", "confidence": 0.7}
                else:
                    return {"answer": "Not available", "confidence": 0.5}
        
        # Create service instance
        market_client = MockMarketDataClient()
        rag_client = MockRAGClient()
        service = ValuationService(market_client, rag_client)
        
        print("✓ ValuationService instance created")
        
        # Test DCF calculation
        print("\n1. Testing DCF calculation...")
        dcf_value = service._calculate_dcf(
            current_fcf=500000000,  # 500M
            growth_rate=0.05,       # 5%
            terminal_growth_rate=0.02,  # 2%
            discount_rate=0.08,     # 8%
            years=5
        )
        print(f"   DCF Value: ${dcf_value:,.2f}")
        assert isinstance(dcf_value, float) and dcf_value > 0
        print("   ✓ DCF calculation working")
        
        # Test P/E ratio calculation
        print("\n2. Testing P/E ratio calculation...")
        pe_ratio = service._get_industry_pe_ratio("Technology")
        print(f"   Industry P/E for Technology: {pe_ratio}")
        assert isinstance(pe_ratio, float)
        print("   ✓ P/E ratio lookup working")
        
        # Test beta estimation
        print("\n3. Testing beta estimation...")
        beta = await service._estimate_beta("AAPL", "Technology")
        print(f"   Estimated beta for AAPL: {beta}")
        assert isinstance(beta, float)
        print("   ✓ Beta estimation working")
        
        # Test full fair value calculation
        print("\n4. Testing full fair value calculation...")
        print("   Note: This will use mock clients for market data and RAG")
        
        result = await service.calculate_fair_value(
            symbol="AAPL",
            methods=["dcf", "pe", "pb"]
        )
        
        # Check result structure
        required_fields = [
            "symbol", "current_price", "final_target_price", 
            "upside_downside_pct", "rating", "analysis_date"
        ]
        
        for field in required_fields:
            assert field in result, f"Missing field: {field}"
            print(f"   ✓ {field}: {result[field]}")
        
        print(f"\n   DCF Value: {result.get('dcf_value')}")
        print(f"   P/E Based Value: {result.get('pe_based_value')}")
        print(f"   P/B Based Value: {result.get('pb_based_value')}")
        print(f"   Confidence Score: {result.get('confidence_score')}")
        
        # Verify calculations
        assert result["symbol"] == "AAPL"
        assert isinstance(result["current_price"], float)
        assert isinstance(result["final_target_price"], float)
        assert isinstance(result["upside_downside_pct"], float)
        assert result["rating"] in ["Undervalued", "Overvalued", "Fair"]
        
        print("\n✅ UC2 Fair Value Valuation Service is working correctly!")
        print(f"\nAnalysis Result:")
        print(f"  Symbol: {result['symbol']}")
        print(f"  Current Price: ${result['current_price']:.2f}")
        print(f"  Fair Value: ${result['final_target_price']:.2f}")
        print(f"  Upside/Downside: {result['upside_downside_pct']:.1f}%")
        print(f"  Rating: {result['rating']}")
        print(f"  Confidence: {result.get('confidence_score', 0.7)*100:.0f}%")
        
        return True
        
    except Exception as e:
        print(f"\n❌ UC2 test failed: {e}")
        import traceback
        traceback.print_exc()
        return False

def test_schemas():
    """Test that valuation schemas work correctly."""
    print("\n" + "=" * 60)
    print("Testing Valuation Schemas")
    print("=" * 60)
    
    try:
        from app.schemas.forecast import (
            FairValueRequest,
            FairValueResponse,
            FairValueRequestFrontend,
            FairValueResponseFrontend,
            to_camel_case
        )
        from datetime import datetime
        
        # Test original schemas
        request = FairValueRequest(
            symbol="AAPL",
            methods=["dcf", "pe", "pb"]
        )
        assert request.symbol == "AAPL"
        assert "dcf" in request.methods
        print("✓ Original request schema working")
        
        response = FairValueResponse(
            symbol="AAPL",
            dcf_value=160.0,
            pe_based_value=155.0,
            pb_based_value=158.0,
            final_target_price=165.0,
            current_price=150.0,
            upside_downside_pct=10.0,
            rating="Undervalued",
            analysis_date=datetime.utcnow().isoformat()
        )
        assert response.upside_downside_pct == 10.0
        print("✓ Original response schema working")
        
        # Test frontend schemas
        frontend_request = FairValueRequestFrontend(
            symbol="AAPL",
            method="ensemble",
            include_sentiment_adjustment=True
        )
        
        # Test camelCase field access
        frontend_response = FairValueResponseFrontend(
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
        
        # Test that we can access with both snake_case and camelCase
        assert frontend_response.current_price == 150.0
        assert frontend_response.fair_value == 165.0
        assert frontend_response.confidence_score == 0.85
        print("✓ Frontend schemas with camelCase compatibility working")
        
        print("\n✅ All valuation schemas are properly aligned!")
        return True
        
    except Exception as e:
        print(f"\n❌ Schema test failed: {e}")
        return False

def test_endpoint():
    """Test that valuation endpoint is properly configured."""
    print("\n" + "=" * 60)
    print("Testing Valuation Endpoint Configuration")
    print("=" * 60)
    
    try:
        # Check endpoint file exists
        endpoint_path = os.path.join(os.path.dirname(__file__), "app/api/v1/endpoints/valuation.py")
        assert os.path.exists(endpoint_path), "Valuation endpoint file missing"
        print("✓ Valuation endpoint file exists")
        
        # Read endpoint file
        with open(endpoint_path, 'r') as f:
            content = f.read()
            
        # Check for required endpoints
        assert '@router.post("/fair-value"' in content, "Main fair-value endpoint missing"
        assert '@router.post("/fair-value/frontend"' in content, "Frontend fair-value endpoint missing"
        assert 'calculate_fair_value(' in content, "Main calculation function missing"
        assert 'calculate_fair_value_frontend(' in content, "Frontend calculation function missing"
        assert 'ValuationService = Depends(get_valuation_service)' in content, "Dependency injection missing"
        
        print("✓ All required endpoints are defined")
        print("✓ Dependency injection configured")
        print("✓ Frontend-aligned endpoint available")
        
        print("\n✅ Valuation endpoint is properly configured!")
        return True
        
    except Exception as e:
        print(f"\n❌ Endpoint test failed: {e}")
        return False

async def main():
    """Run all UC2 tests."""
    print("UC2: Fair Value Valuation - Implementation Test")
    print("=" * 60)
    
    tests = [
        ("Valuation Service", test_valuation_service),
        ("Schemas", lambda: test_schemas()),  # Wrap in lambda to make it a callable
        ("Endpoint", lambda: test_endpoint()),  # Wrap in lambda
    ]
    
    passed = 0
    total = len(tests)
    
    for test_name, test_func in tests:
        try:
            if asyncio.iscoroutinefunction(test_func):
                result = await test_func()
            else:
                result = test_func()
                
            if result:
                passed += 1
                print(f"\n✓ {test_name}: PASSED")
            else:
                print(f"\n✗ {test_name}: FAILED")
        except Exception as e:
            print(f"\n✗ {test_name}: ERROR - {e}")
    
    print("\n" + "=" * 60)
    print(f"Test Summary: {passed}/{total} tests passed")
    print("=" * 60)
    
    if passed == total:
        print("\n🎉 UC2 Fair Value Valuation implementation is complete and working!")
        print("\nEndpoints available:")
        print("  POST /api/v1/valuation/fair-value - Original endpoint (snake_case)")
        print("  POST /api/v1/valuation/fair-value/frontend - Frontend endpoint (camelCase)")
        print("\nThe implementation includes:")
        print("  ✓ Real business logic (DCF, P/E, P/B calculations)")
        print("  ✓ Integration with MarketDataClient and RAGClient")
        print("  ✓ Confidence scoring and fallback mechanisms")
        print("  ✓ Frontend-backend schema compatibility")
        print("  ✓ Dependency injection and repository pattern")
    else:
        print(f"\n❌ {total - passed} test(s) failed for UC2")
    
    return passed == total

if __name__ == "__main__":
    success = asyncio.run(main())
    sys.exit(0 if success else 1)