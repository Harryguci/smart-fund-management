import sys
import os

# Add service path to sys.path
sys.path.append(r"e:\Finace\SmartFund\modules\AIIntelligence\services\NewsCrawlerService")

from app.processing.processor import NewsProcessor
from app.crawler.cafef_scraper import ArticleDetail

import asyncio

async def test_processor():
    processor = NewsProcessor()
    
    # Test case 1: Banking
    article1 = ArticleDetail(
        url="https://cafef.vn/test-banking.chn",
        title="Vietcombank báo lãi khủng trong quý 1",
        summary="Ngân hàng Ngoại thương Việt Nam (mã VCB) vừa công bố kết quả kinh doanh với lợi nhuận tăng trưởng mạnh.",
        content="Trong bối cảnh tín dụng tăng trưởng, VCB đã đạt được kết quả ấn tượng...",
        tickers=["VCB"],
        tags=["Tài chính"]
    )
    
    # Test case 2: Steel (ticker not provided)
    article2 = ArticleDetail(
        url="https://cafef.vn/test-steel.chn",
        title="Tập đoàn Hòa Phát đẩy mạnh xuất khẩu thép sang châu Âu",
        summary="Sản lượng bán hàng của HPG đạt mức cao kỷ lục trong tháng vừa qua.",
        content="Giá quặng sắt thế giới giảm giúp cải thiện biên lợi nhuận của các doanh nghiệp ngành thép...",
        tickers=[],
        tags=[]
    )

    p1 = await processor.process_article(article1)
    print(f"Article 1 Tickers: {p1.tickers}")
    print(f"Article 1 Tags: {p1.tags}")
    
    p2 = await processor.process_article(article2)
    print(f"Article 2 Tickers: {p2.tickers}")
    print(f"Article 2 Tags: {p2.tags}")

if __name__ == "__main__":
    asyncio.run(test_processor())
