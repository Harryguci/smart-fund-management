"""ETL/news-database backed provider for sentiment analysis."""

from __future__ import annotations

import logging
from datetime import datetime
from typing import List, Optional

from sqlalchemy import text

from app.db.session import FeatureStoreSessionLocal
from app.schemas.news import NewsArticle
from app.services.providers.news_provider import NewsProvider

logger = logging.getLogger(__name__)


class EtlNewsDbProvider(NewsProvider):
    """Read news articles from ETL materialized storage in SmartFund_ETL (`etl_news_articles`)."""

    _ALIASES = {
        "VNINDEX": [
            "vnindex",
            "vn-index",
            "vietnam index",
            "vietnam market",
            "hose",
            "ho chi minh stock exchange",
        ],
        "VN30": ["vn30", "vn30 index", "bluechip vietnam", "large cap vietnam"],
        "HNXINDEX": ["hnxindex", "hnx index", "hanoi exchange"],
        "UPCOM": ["upcom", "upcom index"],
        "GOLD": ["gold", "bullion", "precious metal", "xauusd"],
        "COINS": ["coins", "coin", "crypto", "cryptocurrency", "bitcoin", "ethereum", "digital asset"],
        "REAL_ESTATE": ["real estate", "property", "housing", "bat dong san", "bds", "residential", "land"],
    }

    async def get_news_by_ticker(
        self,
        ticker: str,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        query = (ticker or "").strip()
        if not query:
            return []

        keywords = self._expand_keywords(query)
        return await self._query_articles(
            label=query.upper(),
            keywords=keywords,
            limit=limit,
            from_date=from_date,
            to_date=to_date,
        )

    async def get_general_news(
        self,
        keywords: Optional[List[str]] = None,
        limit: int = 50,
        from_date: Optional[datetime] = None,
        to_date: Optional[datetime] = None,
    ) -> List[NewsArticle]:
        terms = [item.strip() for item in (keywords or []) if item and item.strip()]
        label = "GENERAL"
        if terms:
            label = " / ".join(terms[:3]).upper()
        else:
            terms = ["vnindex", "vietnam market", "stocks", "economy", "finance"]

        expanded: List[str] = []
        for item in terms:
            expanded.extend(self._expand_keywords(item))

        return await self._query_articles(
            label=label,
            keywords=expanded,
            limit=limit,
            from_date=from_date,
            to_date=to_date,
        )

    def get_provider_name(self) -> str:
        return "ETLNewsDb"

    async def health_check(self) -> bool:
        try:
            async with FeatureStoreSessionLocal() as session:
                await session.execute(text("SELECT 1"))
            return True
        except Exception as exc:
            logger.warning("ETL news DB provider health check failed: %s", exc)
            return False

    async def _query_articles(
        self,
        *,
        label: str,
        keywords: List[str],
        limit: int,
        from_date: Optional[datetime],
        to_date: Optional[datetime],
    ) -> List[NewsArticle]:
        sanitized_keywords = self._dedupe_keywords(keywords)
        if not sanitized_keywords:
            return []

        clauses: List[str] = []
        date_clauses: List[str] = []
        params: dict[str, object] = {
            "limit": min(max(limit, 1), 200),
        }
        if from_date is not None:
            date_clauses.append("COALESCE(published_at, crawled_at) >= :from_date")
            params["from_date"] = from_date
        if to_date is not None:
            date_clauses.append("COALESCE(published_at, crawled_at) <= :to_date")
            params["to_date"] = to_date
        date_filter = " AND ".join(date_clauses) if date_clauses else "TRUE"

        for index, keyword in enumerate(sanitized_keywords):
            like_key = f"kw_like_{index}"
            exact_key = f"kw_exact_{index}"
            params[like_key] = f"%{keyword.lower()}%"
            params[exact_key] = keyword.lower()
            clauses.append(
                f"""(
                    LOWER(COALESCE(title, '')) LIKE :{like_key}
                    OR LOWER(COALESCE(summary, '')) LIKE :{like_key}
                    OR LOWER(COALESCE(content, '')) LIKE :{like_key}
                    OR LOWER(COALESCE(source, '')) LIKE :{like_key}
                    OR LOWER(COALESCE(author, '')) LIKE :{like_key}
                    OR LOWER(COALESCE(metadata::text, '')) LIKE :{like_key}
                    OR EXISTS (
                        SELECT 1
                        FROM unnest(COALESCE(tickers, ARRAY[]::text[])) AS ticker_value
                        WHERE LOWER(ticker_value) = :{exact_key}
                    )
                    OR EXISTS (
                        SELECT 1
                        FROM unnest(COALESCE(tags, ARRAY[]::text[])) AS tag_value
                        WHERE LOWER(tag_value) LIKE :{like_key}
                    )
                )"""
            )

        sql = text(
            f"""
            SELECT
                url,
                source,
                title,
                summary,
                content,
                author,
                published_at,
                crawled_at,
                tickers,
                metadata::text AS metadata_json
            FROM etl_news_articles
            WHERE
                {date_filter}
                AND ({' OR '.join(clauses)})
            ORDER BY COALESCE(published_at, crawled_at) DESC, crawled_at DESC
            LIMIT :limit
            """
        )

        async with FeatureStoreSessionLocal() as session:
            rows = (await session.execute(sql, params)).mappings().all()

        articles: List[NewsArticle] = []
        seen_urls: set[str] = set()

        for row in rows:
            url = str(row["url"])
            if url in seen_urls:
                continue
            seen_urls.add(url)

            published_at = row["published_at"] or row["crawled_at"]
            if not published_at:
                continue

            tickers = row["tickers"] or []
            first_ticker = tickers[0] if tickers else label

            try:
                articles.append(
                    NewsArticle(
                        title=row["title"],
                        url=url,
                        content=row["content"],
                        summary=row["summary"],
                        source=row["source"] or "ETL",
                        author=row["author"],
                        published_at=published_at,
                        ticker=str(first_ticker).upper() if first_ticker else label,
                        relevance_score=self._estimate_relevance(
                            row["title"],
                            row["summary"],
                            row["content"],
                            row["metadata_json"],
                            sanitized_keywords,
                        ),
                        language="vi",
                    )
                )
            except Exception:
                continue

        return articles

    @classmethod
    def _expand_keywords(cls, query: str) -> List[str]:
        normalized = query.strip().upper().replace(" ", "_").replace("-", "_")
        base = query.strip().lower()
        aliases = cls._ALIASES.get(normalized, [])
        tokens = [base, normalized.lower(), query.strip().replace("_", " ").lower()]
        return cls._dedupe_keywords(tokens + aliases)

    @staticmethod
    def _dedupe_keywords(values: List[str]) -> List[str]:
        result: List[str] = []
        seen: set[str] = set()
        for raw in values:
            value = raw.strip().lower()
            if not value or value in seen:
                continue
            seen.add(value)
            result.append(value)
        return result

    @staticmethod
    def _estimate_relevance(
        title: Optional[str],
        summary: Optional[str],
        content: Optional[str],
        metadata_json: Optional[str],
        keywords: List[str],
    ) -> float:
        haystack = " ".join(
            filter(
                None,
                [
                    title or "",
                    summary or "",
                    (content or "")[:800],
                    metadata_json or "",
                ],
            )
        ).lower()
        if not haystack:
            return 0.0

        matches = sum(1 for keyword in keywords if keyword in haystack)
        if matches <= 0:
            return 0.0
        return min(1.0, 0.35 + matches * 0.15)
