import httpx
from typing import Optional, Dict, List
import logging

from app.core.config import settings

logger = logging.getLogger(__name__)


class RAGClient:
    """
    Client for integrating with FinancialRAGService.
    
    This client fetches financial data from documents (PDFs) to be used
    in fair value calculations and fundamental analysis.
    """
    
    def __init__(self, base_url: Optional[str] = None):
        self.base_url = base_url or settings.RAG_SERVICE_URL
        self.client = httpx.AsyncClient(timeout=60.0)  # Longer timeout for RAG queries
    
    async def get_financial_metrics(
        self, 
        symbol: str, 
        metrics: List[str]
    ) -> Dict:
        """
        Extract specific financial metrics from documents.
        
        Args:
            symbol: Stock ticker symbol
            metrics: List of metrics to extract (e.g., ['revenue_growth', 'eps'])
            
        Returns:
            Extracted financial metrics
        """
        try:
            url = f"{self.base_url}/api/v1/rag/funds/{symbol}/query"
            query = f"Extract the following financial metrics for {symbol}: {', '.join(metrics)}"
            
            response = await self.client.post(url, json={"question": query})
            response.raise_for_status()
            result = response.json()
            
            # Parse the response to extract metrics
            extracted_metrics = {}
            for metric in metrics:
                # Simple parsing - in a real implementation, this would be more sophisticated
                if metric in result.get("answer", "").lower():
                    # Extract numeric value (simplified)
                    extracted_metrics[metric] = self._extract_numeric_value(
                        result["answer"], metric
                    )
            
            return extracted_metrics
        except httpx.HTTPError as e:
            logger.error(f"Failed to get financial metrics for {symbol}: {e}")
            return {}
    
    async def get_fundamentals_summary(self, symbol: str) -> Dict:
        """
        Get a summary of fundamental data for a company.
        
        Args:
            symbol: Stock ticker symbol
            
        Returns:
            Fundamental data summary
        """
        try:
            url = f"{self.base_url}/api/v1/rag/funds/{symbol}/query"
            query = f"Provide a summary of {symbol}'s financial fundamentals including revenue, net income, EPS, and key financial ratios."
            
            response = await self.client.post(url, json={"question": query})
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to get fundamentals summary for {symbol}: {e}")
            return {"answer": "Data not available", "confidence": 0.0, "sources": []}
    
    async def get_industry_data(self, symbol: str, industry_metrics: List[str]) -> Dict:
        """
        Get industry benchmark data for comparison.
        
        Args:
            symbol: Stock ticker symbol
            industry_metrics: List of industry metrics to fetch
            
        Returns:
            Industry benchmark data
        """
        try:
            url = f"{self.base_url}/api/v1/rag/funds/{symbol}/query"
            query = f"Provide industry benchmark data for {symbol}'s sector, including: {', '.join(industry_metrics)}"
            
            response = await self.client.post(url, json={"question": query})
            response.raise_for_status()
            return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to get industry data for {symbol}: {e}")
            return {"answer": "Industry data not available", "confidence": 0.0, "sources": []}
    
    async def upload_document(self, symbol: str, file_path: str) -> Dict:
        """
        Upload a financial document for analysis.
        
        Args:
            symbol: Stock ticker symbol
            file_path: Path to the document file
            
        Returns:
            Upload result
        """
        try:
            url = f"{self.base_url}/api/v1/rag/funds/{symbol}/documents"
            
            with open(file_path, 'rb') as file:
                files = {'file': (file_path.split('/')[-1], file, 'application/pdf')}
                response = await self.client.post(url, files=files)
                response.raise_for_status()
                return response.json()
        except httpx.HTTPError as e:
            logger.error(f"Failed to upload document for {symbol}: {e}")
            return {"error": str(e)}
        except FileNotFoundError:
            logger.error(f"Document file not found: {file_path}")
            return {"error": "File not found"}
    
    async def list_documents(self, symbol: str) -> List[Dict]:
        """
        List documents available for a symbol.
        
        Args:
            symbol: Stock ticker symbol
            
        Returns:
            List of available documents
        """
        try:
            url = f"{self.base_url}/api/v1/rag/funds/{symbol}/documents"
            response = await self.client.get(url)
            response.raise_for_status()
            return response.json().get("documents", [])
        except httpx.HTTPError as e:
            logger.error(f"Failed to list documents for {symbol}: {e}")
            return []
    
    def _extract_numeric_value(self, text: str, metric: str) -> Optional[float]:
        """
        Simple utility to extract numeric values from text.
        In a real implementation, this would use more sophisticated parsing.
        """
        import re
        
        # Simple regex to find numbers
        numbers = re.findall(r'\d+(?:\.\d+)?', text)
        if numbers:
            return float(numbers[0])
        return None
    
    async def close(self):
        """Close the HTTP client."""
        await self.client.aclose()