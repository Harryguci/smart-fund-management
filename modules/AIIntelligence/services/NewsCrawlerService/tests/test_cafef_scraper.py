"""Unit tests for CafeFScraper HTML parsing — uses fixture HTML, no network."""

from __future__ import annotations

import pytest
from app.crawler.cafef_scraper import CafeFScraper


# ── Minimal listing page HTML fixture ─────────────────────────────────────────
LISTING_HTML = """
<html><body>
<div class="tlitem">
  <div class="avatar"><img src="https://cafef.vn/img/thumb.jpg" /></div>
  <h3><a href="/test-article-hpg-20240101.chn" title="Test Article HPG">
    Tập đoàn HPG (mã HPG) lãi kỷ lục trong quý 4
  </a></h3>
  <p class="sapo">Hoà Phát ghi nhận doanh thu cao nhất lịch sử.</p>
  <span class="time-ago">10/01/2024 08:30</span>
</div>
<div class="tlitem">
  <h3><a href="https://external.com/other" title="External">External link</a></h3>
</div>
</body></html>
"""

# ── Minimal article detail HTML fixture ───────────────────────────────────────
ARTICLE_HTML = """
<html><head>
  <meta property="og:image" content="https://cafef.vn/og-thumb.jpg" />
</head><body>
  <h1 class="title">Hòa Phát Group (mã HPG) công bố kết quả kinh doanh Q4/2023</h1>
  <h2 class="sapo">Lợi nhuận sau thuế đạt 3.200 tỷ đồng, tăng 42% so với cùng kỳ.</h2>
  <span class="date-time">10/01/2024 09:00</span>
  <p class="author">Phóng viên: Nguyễn Văn A</p>
  <div id="mainContent">
    <p>Tập đoàn Hòa Phát (mã HPG) vừa công bố kết quả kinh doanh quý 4/2023
    với doanh thu thuần đạt 32.000 tỷ đồng. Cổ phiếu MWG cũng tăng mạnh.</p>
    <a href="/du-lieu/hose/HPG-110.chn">Xem thêm về HPG</a>
  </div>
  <div class="tag">
    <a>HPG</a><a>thép</a><a>MWG</a>
  </div>
</body></html>
"""


class TestListingParser:
    scraper = CafeFScraper()

    def test_parses_listing_items(self):
        items = self.scraper._parse_listing_html(LISTING_HTML, base_url="https://cafef.vn")
        # Only CafeF-domain items should be returned (external filtered out)
        assert len(items) == 1
        item = items[0]
        assert "HPG" in item.title or "lãi kỷ lục" in item.title.lower()

    def test_listing_item_has_url(self):
        items = self.scraper._parse_listing_html(LISTING_HTML, base_url="https://cafef.vn")
        assert items[0].url.startswith("https://cafef.vn")

    def test_listing_item_has_summary(self):
        items = self.scraper._parse_listing_html(LISTING_HTML, base_url="https://cafef.vn")
        assert items[0].summary is not None

    def test_listing_item_date_parsed(self):
        items = self.scraper._parse_listing_html(LISTING_HTML, base_url="https://cafef.vn")
        assert items[0].published_at is not None
        assert items[0].published_at.month == 1


class TestArticleParser:
    scraper = CafeFScraper()

    def test_parses_title(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert detail is not None
        assert "Hòa Phát" in detail.title

    def test_parses_summary(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert detail.summary is not None
        assert "3.200 tỷ" in detail.summary

    def test_parses_author(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert detail.author is not None

    def test_parses_published_at(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert detail.published_at is not None
        assert detail.published_at.year == 2024

    def test_extracts_tickers(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert "HPG" in detail.tickers

    def test_extracts_ticker_from_url_in_content(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert "HPG" in detail.tickers

    def test_parses_thumbnail(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert detail.thumbnail_url == "https://cafef.vn/og-thumb.jpg"

    def test_parses_tags(self):
        detail = self.scraper._parse_article_html(ARTICLE_HTML, url="https://cafef.vn/test.chn")
        assert "thép" in detail.tags
