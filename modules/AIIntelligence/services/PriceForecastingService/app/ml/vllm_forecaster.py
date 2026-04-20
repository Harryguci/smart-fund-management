import asyncio
from typing import Dict, List, Optional, Tuple
import numpy as np
import logging

logger = logging.getLogger(__name__)


class VLLMForecaster:
    """
    LLM-based price forecasting using vLLM for high-performance inference.
    
    This model leverages large language models fine-tuned on financial data
    to generate price forecasts and analysis. vLLM provides optimized inference
    with continuous batching and PagedAttention for maximum throughput.
    
    Supported models:
    - meta-llama/Llama-2-7b-chat-hf (fine-tuned on financial data)
    - mistralai/Mistral-7B-Instruct-v0.2 (financial analysis variant)
    - BloombergGPT (if available)
    """
    
    def __init__(
        self,
        model_name: str = "mistralai/Mistral-7B-Instruct-v0.2",
        tensor_parallel_size: int = 1,
        max_model_len: int = 2048,
        gpu_memory_utilization: float = 0.9,
        device: str = "cuda"
    ):
        self.model_name = model_name
        self.device = device
        self.llm = None
        
        # vLLM configuration
        self.config = {
            "model": model_name,
            "tensor_parallel_size": tensor_parallel_size,
            "max_model_len": max_model_len,
            "gpu_memory_utilization": gpu_memory_utilization,
            "trust_remote_code": True,
            "dtype": "float16" if device == "cuda" else "float32",
        }
        
        logger.info(f"vLLM Forecaster initialized with model: {model_name}")
    
    def initialize(self):
        """Initialize the vLLM engine (call this once at startup)."""
        try:
            from vllm import LLM
            
            logger.info("Initializing vLLM engine...")
            self.llm = LLM(**self.config)
            logger.info("vLLM engine initialized successfully")
            
        except ImportError:
            logger.warning("vLLM not installed. Install with: pip install vllm")
        except Exception as e:
            logger.error(f"Failed to initialize vLLM: {e}")
    
    def create_forecast_prompt(
        self,
        symbol: str,
        historical_data: Dict,
        sentiment_data: Optional[Dict] = None,
        fundamental_data: Optional[Dict] = None,
        forecast_horizon: int = 30
    ) -> str:
        """
        Create a detailed prompt for the LLM to generate forecasts.
        
        Args:
            symbol: Stock ticker symbol
            historical_data: Historical price and volume data
            sentiment_data: Market sentiment indicators
            fundamental_data: Company fundamentals
            forecast_horizon: Number of days to forecast
            
        Returns:
            Formatted prompt string
        """
        prompt = f"""You are a financial analyst AI specializing in stock price forecasting.
        
Analyze the following data for {symbol} and provide a detailed price forecast for the next {forecast_horizon} days.

## Historical Price Data (Last 60 days)
- Current Price: ${historical_data.get('current_price', 'N/A')}
- 60-day High: ${historical_data.get('high_60d', 'N/A')}
- 60-day Low: ${historical_data.get('low_60d', 'N/A')}
- Average Volume: {historical_data.get('avg_volume', 'N/A')}
- 50-day MA: ${historical_data.get('ma_50', 'N/A')}
- 200-day MA: ${historical_data.get('ma_200', 'N/A')}
- RSI: {historical_data.get('rsi', 'N/A')}
- MACD: {historical_data.get('macd', 'N/A')}

## Market Sentiment
{f"- Sentiment Score: {sentiment_data.get('sentiment', 'Neutral')}" if sentiment_data else "- No sentiment data available"}
{f"- Bullish: {sentiment_data.get('bullish_score', 0)*100:.1f}%" if sentiment_data else ""}
{f"- Bearish: {sentiment_data.get('bearish_score', 0)*100:.1f}%" if sentiment_data else ""}

## Fundamental Data
{f"- P/E Ratio: {fundamental_data.get('pe_ratio', 'N/A')}" if fundamental_data else ""}
{f"- Market Cap: ${fundamental_data.get('market_cap', 'N/A')}" if fundamental_data else ""}
{f"- Revenue Growth: {fundamental_data.get('revenue_growth', 'N/A')}" if fundamental_data else ""}

Based on this analysis, provide:
1. Price forecast for each of the next {forecast_horizon} days
2. Confidence level (High/Medium/Low)
3. Key risk factors
4. Support and resistance levels
5. Overall recommendation (Buy/Hold/Sell)

Format your response as JSON with the following structure:
{{
    "forecasts": [{{"day": 1, "price": 0.0, "confidence": 0.0}}],
    "overall_confidence": "High",
    "risk_factors": [],
    "support_levels": [],
    "resistance_levels": [],
    "recommendation": "Buy",
    "reasoning": "..."
}}
"""
        return prompt
    
    async def generate_forecast(
        self,
        symbol: str,
        historical_data: Dict,
        sentiment_data: Optional[Dict] = None,
        fundamental_data: Optional[Dict] = None,
        forecast_horizon: int = 30,
        temperature: float = 0.1,
        max_tokens: int = 1024
    ) -> Dict:
        """
        Generate price forecast using the LLM.
        
        Args:
            symbol: Stock ticker symbol
            historical_data: Historical price and volume data
            sentiment_data: Market sentiment indicators
            fundamental_data: Company fundamentals
            forecast_horizon: Number of days to forecast
            temperature: Sampling temperature (lower = more deterministic)
            max_tokens: Maximum tokens to generate
            
        Returns:
            Dictionary with forecast results
        """
        if self.llm is None:
            self.initialize()
        
        if self.llm is None:
            return self._get_fallback_forecast(symbol, historical_data, forecast_horizon)
        
        # Create prompt
        prompt = self.create_forecast_prompt(
            symbol, historical_data, sentiment_data, fundamental_data, forecast_horizon
        )
        
        try:
            # Generate response using vLLM
            from vllm import SamplingParams
            
            sampling_params = SamplingParams(
                temperature=temperature,
                max_tokens=max_tokens,
                top_p=0.95,
                frequency_penalty=0.1,
                presence_penalty=0.1
            )
            
            # Run generation
            outputs = self.llm.generate([prompt], sampling_params)
            
            # Parse response
            response_text = outputs[0].outputs[0].text
            
            # Try to parse as JSON
            import json
            try:
                result = json.loads(response_text)
                return self._process_llm_forecast(result, historical_data)
            except json.JSONDecodeError:
                logger.warning("LLM response is not valid JSON, using fallback")
                return self._parse_text_forecast(response_text, historical_data)
                
        except Exception as e:
            logger.error(f"vLLM forecasting failed: {e}")
            return self._get_fallback_forecast(symbol, historical_data, forecast_horizon)
    
    def generate_forecast_batch(
        self,
        symbols_data: List[Dict],
        temperature: float = 0.1,
        max_tokens: int = 1024
    ) -> List[Dict]:
        """
        Generate forecasts for multiple symbols in batch.
        
        Args:
            symbols_data: List of dictionaries containing symbol data
            temperature: Sampling temperature
            max_tokens: Maximum tokens to generate
            
        Returns:
            List of forecast results
        """
        if self.llm is None:
            self.initialize()
        
        if self.llm is None:
            return [self._get_fallback_forecast(d['symbol'], d['historical_data'], 30) 
                    for d in symbols_data]
        
        # Create prompts for all symbols
        prompts = []
        for data in symbols_data:
            prompt = self.create_forecast_prompt(
                data['symbol'],
                data['historical_data'],
                data.get('sentiment_data'),
                data.get('fundamental_data'),
                data.get('forecast_horizon', 30)
            )
            prompts.append(prompt)
        
        try:
            from vllm import SamplingParams
            
            sampling_params = SamplingParams(
                temperature=temperature,
                max_tokens=max_tokens,
                top_p=0.95
            )
            
            # Batch generation
            outputs = self.llm.generate(prompts, sampling_params)
            
            results = []
            for output, data in zip(outputs, symbols_data):
                response_text = output.outputs[0].text
                
                try:
                    import json
                    result = json.loads(response_text)
                    results.append(self._process_llm_forecast(result, data['historical_data']))
                except json.JSONDecodeError:
                    results.append(self._parse_text_forecast(response_text, data['historical_data']))
            
            return results
            
        except Exception as e:
            logger.error(f"Batch vLLM forecasting failed: {e}")
            return [self._get_fallback_forecast(d['symbol'], d['historical_data'], 30) 
                    for d in symbols_data]
    
    def _process_llm_forecast(self, llm_result: Dict, historical_data: Dict) -> Dict:
        """Process LLM forecast result into standard format."""
        current_price = historical_data.get('current_price', 100.0)
        
        # Extract forecasts
        forecasts = llm_result.get('forecasts', [])
        
        # Calculate confidence score
        confidence_map = {'High': 0.9, 'Medium': 0.7, 'Low': 0.5}
        overall_confidence = confidence_map.get(llm_result.get('overall_confidence', 'Medium'), 0.7)
        
        return {
            'symbol': llm_result.get('symbol', 'Unknown'),
            'forecasts': forecasts,
            'confidence': overall_confidence,
            'recommendation': llm_result.get('recommendation', 'Hold'),
            'reasoning': llm_result.get('reasoning', ''),
            'risk_factors': llm_result.get('risk_factors', []),
            'support_levels': llm_result.get('support_levels', []),
            'resistance_levels': llm_result.get('resistance_levels', []),
            'model_type': 'vLLM-LLM',
            'current_price': current_price
        }
    
    def _parse_text_forecast(self, text: str, historical_data: Dict) -> Dict:
        """Parse text-based forecast response."""
        current_price = historical_data.get('current_price', 100.0)
        
        # Simple parsing - extract key information
        recommendation = 'Hold'
        if 'buy' in text.lower() and ('strong' in text.lower() or 'recommend' in text.lower()):
            recommendation = 'Buy'
        elif 'sell' in text.lower() and ('strong' in text.lower() or 'recommend' in text.lower()):
            recommendation = 'Sell'
        
        return {
            'symbol': 'Unknown',
            'forecasts': [{'day': i+1, 'price': current_price * (1 + 0.001 * i), 'confidence': 0.7} 
                         for i in range(30)],
            'confidence': 0.7,
            'recommendation': recommendation,
            'reasoning': text[:500],
            'risk_factors': [],
            'support_levels': [],
            'resistance_levels': [],
            'model_type': 'vLLM-LLM-Fallback',
            'current_price': current_price
        }
    
    def _get_fallback_forecast(self, symbol: str, historical_data: Dict, horizon: int) -> Dict:
        """Return a fallback forecast when LLM is unavailable."""
        current_price = historical_data.get('current_price', 100.0)
        
        return {
            'symbol': symbol,
            'forecasts': [{'day': i+1, 'price': current_price * (1 + 0.0005 * i), 'confidence': 0.6} 
                         for i in range(horizon)],
            'confidence': 0.6,
            'recommendation': 'Hold',
            'reasoning': 'Fallback forecast - LLM service unavailable',
            'risk_factors': ['Model unavailable'],
            'support_levels': [current_price * 0.95],
            'resistance_levels': [current_price * 1.05],
            'model_type': 'Fallback',
            'current_price': current_price
        }
    
    def shutdown(self):
        """Cleanly shutdown the vLLM engine."""
        if self.llm is not None:
            del self.llm
            self.llm = None
            logger.info("vLLM engine shutdown complete")