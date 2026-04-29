"""Unit tests for CafeF scraper — ticker extractor and date parser."""

from __future__ import annotations

import pytest
from datetime import datetime

from app.crawler.ticker_extractor import (
    extract_tickers_from_tags,
    extract_tickers_from_text,
    extract_tickers_from_url,
    merge_tickers,
)


class TestTickerExtractorFromText:
    def test_parenthetical_ma_pattern(self):
        text = "Cổ phiếu HPG (mã HPG) tăng mạnh hôm nay."
        result = extract_tickers_from_text(text)
        assert "HPG" in result

    def test_parenthetical_ma_ck_pattern(self):
        text = "Tập đoàn Vinamilk (mã CK: VNM) công bố kết quả."
        result = extract_tickers_from_text(text)
        assert "VNM" in result

    def test_co_phieu_pattern(self):
        text = "Nhà đầu tư đang mua cổ phiếu MWG với khối lượng lớn."
        result = extract_tickers_from_text(text)
        assert "MWG" in result

    def test_blacklist_filtered(self):
        text = "Theo CEO công ty, GDP Việt Nam tăng trưởng tốt."
        result = extract_tickers_from_text(text)
        assert "CEO" not in result
        assert "GDP" not in result

    def test_multiple_tickers(self):
        text = "(mã HPG) và (mã VNM) đều tăng trưởng trong quý."
        result = extract_tickers_from_text(text)
        assert "HPG" in result
        assert "VNM" in result

    def test_empty_text(self):
        assert extract_tickers_from_text("") == []


class TestTickerExtractorFromUrl:
    def test_hose_url(self):
        url = "https://cafef.vn/du-lieu/hose/HPG-110.chn"
        result = extract_tickers_from_url(url)
        assert "HPG" in result

    def test_hnx_url(self):
        url = "https://cafef.vn/du-lieu/hnx/SHB-123.chn"
        result = extract_tickers_from_url(url)
        assert "SHB" in result

    def test_non_stock_url(self):
        url = "https://cafef.vn/tin-tuc/article.chn"
        result = extract_tickers_from_url(url)
        assert result == []


class TestTickerExtractorFromTags:
    def test_valid_ticker_tags(self):
        tags = ["HPG", "VNM", "MWG", "phân tích", "thị trường"]
        result = extract_tickers_from_tags(tags)
        assert "HPG" in result
        assert "VNM" in result
        assert "MWG" in result
        # Non-ticker words should not appear
        assert "phân tích" not in result

    def test_blacklisted_tags(self):
        tags = ["CEO", "IPO", "GDP"]
        result = extract_tickers_from_tags(tags)
        assert result == []


class TestMergeTickers:
    def test_deduplication(self):
        result = merge_tickers(["HPG", "VNM"], ["HPG", "MWG"])
        assert result == sorted({"HPG", "VNM", "MWG"})

    def test_empty_lists(self):
        assert merge_tickers([], []) == []
