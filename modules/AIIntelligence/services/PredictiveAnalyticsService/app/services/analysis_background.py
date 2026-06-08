"""
Tác vụ nền cho việc tạo báo cáo phân tích AI theo lịch.

Mô-đun này cung cấp:
- Tác vụ nền định kỳ tạo báo cáo cho tất cả mã đang hoạt động
- Lập lịch theo cron có thể cấu hình
- Tôn trọng cấu hình bộ lập lịch từ cơ sở dữ liệu
"""

import asyncio
import logging
from datetime import datetime, timezone
from typing import Any, Optional

from app.core.config import settings
from app.db.session import feature_store_session_maker
from app.db.repositories.feature_store import FeatureStoreRepository
from app.services.analysis_agent import AnalysisAgentService
from app.services.market_data_client import fetch_active_symbols
from app.services.cron_utils import is_cron_match

logger = logging.getLogger(__name__)


async def run_scheduled_analysis_reports():
    """Tác vụ nền để tạo sẵn báo cáo phân tích AI cho tất cả mã đang hoạt động."""
    logger.info("Đang khởi động tác vụ nền tạo báo cáo phân tích AI theo lịch")
    
    while True:
        try:
            async with feature_store_session_maker() as session:
                repo = FeatureStoreRepository(session)
                scheduler_settings = await repo.get_scheduler_settings()
                
                if not scheduler_settings.enabled:
                    logger.debug("Báo cáo phân tích theo lịch đã tắt, ngủ 60 giây trước khi kiểm tra lại")
                    await asyncio.sleep(60)
                    continue
                
                # Xác định các mã cần xử lý
                symbol_filter = scheduler_settings.symbol_filter or ["*"]
                
                if symbol_filter == ["*"] or symbol_filter == "*":
                    symbols = await fetch_active_symbols()
                    if not symbols:
                        logger.warning("Không lấy được mã đang hoạt động, dùng danh sách dự phòng")
                        symbols = ["AAPL", "VNINDEX"]
                else:
                    symbols = [s.strip().upper() for s in symbol_filter if s.strip()]
                
                if not symbols:
                    logger.warning("Không có mã nào để xử lý cho tác vụ phân tích theo lịch")
                    await asyncio.sleep(60)
                    continue
                
                logger.info(
                    "Đang chạy tạo báo cáo phân tích theo lịch cho %d mã: %s",
                    len(symbols),
                    symbols[:5]
                )
                
                results = {"completed": 0, "failed": 0, "skipped": 0}

                for symbol in symbols:
                    try:
                        logger.debug("Đang tạo báo cáo phân tích theo lịch cho %s", symbol)
                        report = await _generate_report_for_symbol_isolated(
                            symbol,
                            force_regenerate=False,
                        )
                        if report:
                            if report.status == "completed":
                                results["completed"] += 1
                            elif report.status == "failed":
                                results["failed"] += 1
                            else:
                                results["skipped"] += 1
                        else:
                            results["skipped"] += 1
                    except Exception as e:
                        logger.error("Không thể tạo báo cáo theo lịch cho %s: %s", symbol, e)
                        results["failed"] += 1
                
                # Cập nhật thời điểm chạy gần nhất
                await repo.update_scheduler_last_run()
                
                logger.info(
                    "Hoàn tất tạo báo cáo phân tích theo lịch: "
                    "completed=%d, failed=%d, skipped=%d. "
                    "Lần kiểm tra tiếp theo sau 1 giờ.",
                    results["completed"],
                    results["failed"],
                    results["skipped"]
                )
            
            # Kiểm tra mỗi giờ; phần đánh giá cron trong vòng lặp
            # có thể tối ưu sau để ngủ đến thời điểm cron tiếp theo
            await asyncio.sleep(3600)
            
        except asyncio.CancelledError:
            logger.info("Tác vụ tạo báo cáo phân tích theo lịch đã bị hủy")
            break
        except Exception as e:
            logger.error("Lỗi trong tác vụ tạo báo cáo phân tích theo lịch: %s", e)
            await asyncio.sleep(300)  # Chờ 5 phút trước khi thử lại nếu lỗi


async def _generate_report_for_symbol_isolated(
    symbol: str,
    force_regenerate: bool,
) -> Optional[Any]:
    """Run report generation in its own DB session so one failure does not poison the batch."""
    async with feature_store_session_maker() as session:
        repo = FeatureStoreRepository(session)
        service = AnalysisAgentService(repo)
        try:
            return await service.generate_report_for_symbol(
                symbol,
                force_regenerate=force_regenerate,
            )
        except Exception:
            await session.rollback()
            raise


async def generate_reports_for_symbols(
    symbols: list[str],
    force_regenerate: bool = False
) -> dict:
    """
    Tạo (hoặc tạo lại) báo cáo phân tích cho một danh sách mã.
    
    Args:
        symbols: Danh sách mã chứng khoán, hoặc ["*"] cho tất cả mã đang hoạt động
        force_regenerate: Nếu True, tạo lại ngay cả khi báo cáo đã tồn tại
        
    Returns:
        Dict với bản tóm tắt kết quả
    """
    results = {"completed": 0, "failed": 0, "skipped": 0, "total": len(symbols)}

    if symbols == ["*"] or symbols == "*":
        symbols = await fetch_active_symbols()
        if not symbols:
            symbols = ["AAPL", "VNINDEX"]

    for symbol in symbols:
        try:
            report = await _generate_report_for_symbol_isolated(
                symbol,
                force_regenerate=force_regenerate,
            )
            if report:
                if report.status == "completed":
                    results["completed"] += 1
                elif report.status == "failed":
                    results["failed"] += 1
                else:
                    results["skipped"] += 1
            else:
                results["skipped"] += 1
        except Exception as e:
            logger.error("Không thể tạo báo cáo cho %s: %s", symbol, e, exc_info=True)
            results["failed"] += 1

    results["total"] = len(symbols)
    logger.info(
        "Hoàn tất trigger báo cáo phân tích: completed=%d failed=%d skipped=%d total=%d",
        results["completed"],
        results["failed"],
        results["skipped"],
        results["total"],
    )
    return results
