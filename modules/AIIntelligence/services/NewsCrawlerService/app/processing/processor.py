"""
News processing pipeline — classifies and enriches crawled articles.
Supports both CafeF (ArticleDetail) and VNEconomy (VneArticleDetail) types.
"""

from __future__ import annotations

import logging
from typing import Any, List, Set

from app.crawler.ticker_extractor import (
    extract_tickers_from_tags,
    extract_tickers_from_text,
    extract_tickers_from_url,
    merge_tickers,
)
from app.processing.entity_extractor import extract_entities_and_themes
from app.processing.llm_classifier import LLMClassifier

logger = logging.getLogger(__name__)

# ── Sector Mappings ────────────────────────────────────────────────────────────
_SECTOR_KEYWORDS = {
    "Ngân hàng": ["ngân hàng", "lãi suất", "tín dụng", "vcb", "bid", "ctg", "tcb", "mbb", "vp b", "acb"],
    "Bất động sản": ["bất động sản", "nhà đất", "dự án", "căn hộ", "vhm", "vic", "nvl", "dxg", "pdr", "dig"],
    "Thép": ["thép", "quặng sắt", "hpg", "hsg", "nkg"],
    "Chứng khoán": ["chứng khoán", "thị trường", "tự doanh", "ssi", "vnd", "vci", "hcm", "shs"],
    "Dầu khí": ["dầu khí", "xăng dầu", "giá dầu", "pvs", "pvd", "gas", "plx", "bsr"],
    "Công nghệ": ["công nghệ", "phần mềm", "chuyển đổi số", "fpt", "cmg", "elc"],
    "Bán lẻ": ["bán lẻ", "siêu thị", "tiêu dùng", "mwg", "frt", "dgw", "msn"],
    "Thực phẩm & Đồ uống": ["thực phẩm", "đồ uống", "thủy sản", "vnm", "msn", "sab", "vhc", "anv"],
    "Năng lượng": ["năng lượng", "điện", "thủy điện", "nhiệt điện", "pow", "ree", "pc1", "geg"],
    "Xây dựng & Vật liệu": ["xây dựng", "đầu tư công", "ximăng", "vgc", "hbc", "ctd", "vcg", "hhv"],
}

_TICKER_TO_SECTOR = {
    "VCB": "Ngân hàng", "BID": "Ngân hàng", "CTG": "Ngân hàng", "TCB": "Ngân hàng", "MBB": "Ngân hàng",
    "VPB": "Ngân hàng", "ACB": "Ngân hàng", "STB": "Ngân hàng", "HDB": "Ngân hàng", "TPB": "Ngân hàng",
    "VHM": "Bất động sản", "VIC": "Bất động sản", "NVL": "Bất động sản", "DXG": "Bất động sản", "PDR": "Bất động sản",
    "DIG": "Bất động sản", "NLG": "Bất động sản", "KDH": "Bất động sản", "VRE": "Bất động sản",
    "HPG": "Thép", "HSG": "Thép", "NKG": "Thép",
    "SSI": "Chứng khoán", "VND": "Chứng khoán", "VCI": "Chứng khoán", "HCM": "Chứng khoán", "SHS": "Chứng khoán",
    "FPT": "Công nghệ", "CMG": "Công nghệ",
    "MWG": "Bán lẻ", "FRT": "Bán lẻ", "DGW": "Bán lẻ", "MSN": "Bán lẻ/Tiêu dùng",
    "VNM": "Thực phẩm & Đồ uống", "SAB": "Thực phẩm & Đồ uống",
    "PVS": "Dầu khí", "PVD": "Dầu khí", "GAS": "Dầu khí", "PLX": "Dầu khí", "BSR": "Dầu khí",
}


class NewsProcessor:
    """
    Enriches crawled articles with improved ticker extraction, 
    sector classification, and tag identification.
    
    Works with any article-like object that has:
      - title, summary, content, tickers, tags attributes
    """

    def __init__(self) -> None:
        self.llm = LLMClassifier()

    async def process_article(self, detail: Any) -> Any:
        """
        Analyze and enrich the article detail object.
        Modifies the object in-place and returns it.
        
        Accepts both CafeF ArticleDetail and VNEconomy VneArticleDetail.
        """
        # 1. Rule-based refinement
        self._refine_tickers_rules(detail)
        rule_sectors = self._classify_sectors_rules(detail)
        rule_entity_data = extract_entities_and_themes(
            title=detail.title,
            summary=detail.summary,
            content=detail.content,
            tags=detail.tags,
            tickers=detail.tickers,
        )

        # 2. LLM-based refinement (if enabled)
        llm_data = await self.llm.classify(detail)
        
        # Merge results
        detail.tickers = merge_tickers(detail.tickers, llm_data.get("tickers", []))
        
        all_sectors = set(rule_sectors)
        all_sectors.update(llm_data.get("sectors", []))
        
        # 3. Add Sectors to Tags
        for sector in sorted(list(all_sectors)):
            if sector not in detail.tags:
                detail.tags.append(sector)
        
        metadata = dict(getattr(detail, "metadata", {}) or {})
        if llm_data.get("sentiment"):
            metadata["llm_sentiment"] = llm_data["sentiment"]
        metadata["entities"] = rule_entity_data["entities"]
        metadata["entity_keys"] = rule_entity_data["entity_keys"]
        metadata["themes"] = rule_entity_data["themes"]
        metadata["primary_entity"] = rule_entity_data["primary_entity"]
        metadata["primary_theme"] = rule_entity_data["primary_theme"]
        if llm_data.get("entities"):
            metadata["llm_entities"] = llm_data["entities"]
        if llm_data.get("themes"):
            metadata["llm_themes"] = llm_data["themes"]
        detail.metadata = metadata

        return detail

    def _refine_tickers_rules(self, detail: Any) -> None:
        """Improve ticker extraction using combined text (rules)."""
        combined_text = f"{detail.title} {detail.summary or ''} {detail.content or ''}"
        
        tickers_text = extract_tickers_from_text(combined_text)
        tickers_tags = extract_tickers_from_tags(detail.tags)
        
        detail.tickers = merge_tickers(detail.tickers, tickers_text, tickers_tags)

    def _classify_sectors_rules(self, detail: Any) -> List[str]:
        """Classify the article into one or more sectors using rules."""
        found_sectors: Set[str] = set()
        
        for ticker in detail.tickers:
            sector = _TICKER_TO_SECTOR.get(ticker)
            if sector:
                found_sectors.add(sector)

        combined_text = f"{detail.title} {detail.summary or ''}".lower()
        for sector, keywords in _SECTOR_KEYWORDS.items():
            if any(kw in combined_text for kw in keywords):
                found_sectors.add(sector)

        return sorted(list(found_sectors))
