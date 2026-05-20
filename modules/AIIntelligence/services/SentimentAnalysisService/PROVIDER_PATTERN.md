# Provider Pattern for News Data Sources

The SentimentAnalysisService implements the **Provider Pattern** for news data sources, making it easy to switch between different providers or implement your own custom news crawler.

## Architecture

```
NewsProvider (Abstract Base Class)
├── EtlNewsDbProvider          ✅ Implemented — `SmartFund_ETL.etl_news_articles` (ETL pipeline output)
├── ProviderSystemNewsProvider ✅ Implemented — HTTP gateway when configured
├── AlphaVantageProvider      ✅ Implemented
├── NewsAPIProvider            ✅ Implemented
└── CustomCrawlerProvider      📝 Template provided
    ├── RSSFeedProvider        📝 Example
    └── YourCustomProvider     🔧 Implement your own
```

Downstream services should use **ETL materialized news** or **third-party/news-gateway HTTP APIs**, not **NewsCrawlerService** directly.

## Available Providers

### 1. Alpha Vantage Provider

- **Status**: ✅ Fully implemented
- **API**: Alpha Vantage News Sentiment API
- **Features**:
  - Ticker-specific news with relevance scores
  - Sentiment scores included
  - High-quality financial data
- **Setup**: Set `ALPHA_VANTAGE_API_KEY` in `.env`

### 2. NewsAPI Provider

- **Status**: ✅ Fully implemented
- **API**: NewsAPI Everything endpoint
- **Features**:
  - General financial news
  - Keyword-based search
  - Wide coverage of sources
- **Setup**: Set `NEWSAPI_KEY` in `.env`

### 3. Custom Crawler Provider

- **Status**: 📝 Template provided
- **Purpose**: Implement your own web crawler
- **Use Cases**:
  - Crawl specific financial websites
  - Parse RSS feeds
  - Scrape blogs or forums
  - Use Selenium for JS-heavy sites

## Usage

### Using the Factory Pattern

```python
from app.services.providers.provider_factory import NewsProviderFactory, ProviderType

# Create a specific provider
provider = NewsProviderFactory.create_provider(ProviderType.ALPHA_VANTAGE)

# Or get the default provider (tries Alpha Vantage → NewsAPI → Custom Crawler)
provider = NewsProviderFactory.get_default_provider()

# Fetch news
articles = await provider.get_news_by_ticker("AAPL", limit=50)
```

### Using the Singleton

```python
from app.services.providers.provider_factory import get_news_provider

# Get the global provider instance
provider = get_news_provider()
articles = await provider.get_news_by_ticker("AAPL")
```

### Runtime Provider Switching

```python
from app.services.providers.provider_factory import set_news_provider
from app.services.providers.newsapi_provider import NewsAPIProvider

# Switch to a different provider at runtime
new_provider = NewsAPIProvider(api_key="your_key")
set_news_provider(new_provider)
```

## Implementing Your Own Provider

### Step 1: Create a new provider class

```python
# app/services/providers/my_custom_provider.py
from app.services.providers.news_provider import NewsProvider
from app.schemas.news import NewsArticle

class MyCustomProvider(NewsProvider):
    def __init__(self, some_config: str):
        self.config = some_config

    async def get_news_by_ticker(self, ticker: str, ...) -> List[NewsArticle]:
        # Your implementation here
        # 1. Crawl website/API
        # 2. Parse HTML/JSON
        # 3. Convert to NewsArticle objects
        # 4. Return list
        return articles

    async def get_general_news(self, keywords, ...) -> List[NewsArticle]:
        # Your implementation
        return articles

    def get_provider_name(self) -> str:
        return "MyCustomProvider"

    async def health_check(self) -> bool:
        # Check if your source is accessible
        return True
```

### Step 2: Register in the factory (optional)

```python
# app/services/providers/provider_factory.py
from app.services.providers.my_custom_provider import MyCustomProvider

class ProviderType(str, Enum):
    ALPHA_VANTAGE = "alpha_vantage"
    NEWSAPI = "newsapi"
    MY_CUSTOM = "my_custom"  # Add your provider

    @staticmethod
    def create_provider(provider_type: ProviderType, ...) -> NewsProvider:
        # ...existing code...
        elif provider_type == ProviderType.MY_CUSTOM:
            return MyCustomProvider(some_config="...")
```

### Step 3: Use your provider

```python
provider = MyCustomProvider(some_config="...")
articles = await provider.get_news_by_ticker("AAPL")
```

## Benefits of Provider Pattern

✅ **Easy Switching**: Change providers with one line of code  
✅ **Testability**: Mock providers for unit tests  
✅ **Extensibility**: Add new providers without changing existing code  
✅ **Flexibility**: Mix multiple providers or switch based on quota/performance  
✅ **Future-Proof**: Easy to migrate when requirements change

## Configuration

Set provider API keys in `.env`:

```bash
# Alpha Vantage
ALPHA_VANTAGE_API_KEY=your_key_here

# NewsAPI
NEWSAPI_KEY=your_key_here
```

## Next Steps

1. ✅ Provider pattern implemented
2. 📝 Add your custom crawler when needed
3. 🔧 Implement RSS feed provider if desired
4. 🔧 Add provider health monitoring
5. 🔧 Implement provider fallback strategy (if one fails, try another)

---

**Files Created**:

- `app/services/providers/news_provider.py` - Abstract base class
- `app/services/providers/alpha_vantage_provider.py` - Alpha Vantage implementation
- `app/services/providers/newsapi_provider.py` - NewsAPI implementation
- `app/services/providers/custom_crawler_provider.py` - Custom crawler template
- `app/services/providers/provider_factory.py` - Factory for creating providers
- `app/schemas/news.py` - News article schemas
