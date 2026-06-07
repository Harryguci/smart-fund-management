import logging
import os
import asyncio
from fastapi import APIRouter, Depends, HTTPException, Query, Body
from fastapi.responses import FileResponse
from typing import List, Optional
from sqlalchemy.ext.asyncio import AsyncSession

from app.db.repositories.feature_store import FeatureStoreRepository
from app.db.session import get_feature_store_db
from app.services.analysis_agent import AnalysisAgentService
from app.services.analysis_background import generate_reports_for_symbols
from app.schemas.price import (
    AnalysisReportResponse,
    AnalysisReportSummaryItem,
    AnalysisTriggerRequest,
    AnalysisTriggerResponse,
    AnalysisSchedulerSettingsResponse,
    AnalysisSchedulerSettingsRequest
)

logger = logging.getLogger(__name__)

router = APIRouter()


def _collect_chart_paths(metadata: Optional[dict]) -> list[str]:
    """Gather chart image paths from report metadata, skipping missing files."""
    if not metadata:
        return []
    paths: list[str] = []
    for item in metadata.get("chart_paths") or []:
        if isinstance(item, str) and os.path.isfile(item):
            paths.append(item)
    for item in (metadata.get("chart_paths_by_tier") or {}).values():
        if isinstance(item, str) and os.path.isfile(item):
            paths.append(item)
    compare = metadata.get("compare_chart_path")
    if isinstance(compare, str) and os.path.isfile(compare):
        paths.append(compare)
    return paths


async def _resolve_docx_path(report, symbol: str, db: AsyncSession) -> Optional[str]:
    """Return an on-disk DOCX path, regenerating from DB content when the file is missing."""
    if report.file_path and os.path.isfile(report.file_path):
        return report.file_path

    if not report.content:
        return None

    from app.services.docx_generator import DocxReportGenerator

    metadata = report.metadata_json or {}
    docx_path = DocxReportGenerator(symbol).generate(
        content=report.content,
        report_id=report.id,
        metadata=metadata,
        chart_paths=_collect_chart_paths(metadata),
    )
    if not docx_path:
        return None

    report.file_path = docx_path
    report.status = "completed"
    await db.commit()
    await db.refresh(report)
    return docx_path


async def _run_trigger_analysis_job(symbols: list[str], force_regenerate: bool) -> None:
    """Run analysis generation in the background so the HTTP request can return immediately."""
    try:
        await generate_reports_for_symbols(symbols=symbols, force_regenerate=force_regenerate)
    except Exception as exc:
        logger.error("Background analysis trigger failed: %s", exc, exc_info=True)


@router.get("/{symbol}", response_model=AnalysisReportResponse)
async def get_ai_analysis(
    symbol: str,
    db: AsyncSession = Depends(get_feature_store_db),
    format: str = Query("json", description="Định dạng phản hồi: 'json' hoặc 'docx'")
):
    """
    Lấy báo cáo phân tích đầu tư do AI tạo mới nhất cho một mã chứng khoán.
    
    Endpoint này chỉ truy xuất báo cáo đã có trong cơ sở dữ liệu.
    Báo cáo được tạo sẵn bởi tác vụ nền theo lịch hoặc được kích hoạt thủ công.
    Không tạo mới theo thời gian thực.
    
    Nếu format=docx, trả về file .docx vật lý để tải xuống nếu có.
    """
    repo = FeatureStoreRepository(db)
    report = await repo.get_latest_analysis_report(symbol)
    
    if not report:
        raise HTTPException(
            status_code=404,
            detail=f"Không tìm thấy báo cáo phân tích cho {symbol}. "
                   f"Báo cáo được tạo theo lịch. "
                   f"Quản trị viên có thể kích hoạt tạo báo cáo thủ công."
        )
    
    if format == "docx":
        docx_path = await _resolve_docx_path(report, symbol, db)
        if not docx_path:
            raise HTTPException(
                status_code=404,
                detail=f"File DOCX không khả dụng cho {symbol}. "
                       f"Báo cáo đã tồn tại trong cơ sở dữ liệu nhưng chưa có file vật lý."
            )
        return FileResponse(
            path=docx_path,
            filename=f"{symbol}_PhanTichAI_{report.generated_at.strftime('%Y%m%d')}.docx",
            media_type="application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        )
    
    return AnalysisReportResponse(
        symbol=report.symbol,
        generated_at=report.generated_at,
        content=report.content,
        metadata=report.metadata_json,
        forecast_id=report.forecast_id,
        file_path=report.file_path,
        status=report.status
    )


@router.get("/", response_model=List[AnalysisReportSummaryItem])
async def list_analysis_reports(
    symbol: Optional[str] = Query(None, description="Lọc theo mã"),
    status: Optional[str] = Query(None, description="Lọc theo trạng thái (completed, failed, pending)"),
    db: AsyncSession = Depends(get_feature_store_db)
):
    """
    Liệt kê tất cả báo cáo phân tích với bộ lọc tùy chọn.
    Nếu không cung cấp bộ lọc mã, trả về báo cáo mới nhất theo từng mã.
    """
    repo = FeatureStoreRepository(db)
    
    if symbol:
        reports = await repo.list_analysis_reports(symbol=symbol, status=status, limit=50)
        return [
            AnalysisReportSummaryItem(
                symbol=r.symbol,
                generated_at=r.generated_at,
                status=r.status,
                has_file=r.file_path is not None,
                report_id=r.id
            )
            for r in reports
        ]
    else:
        # Trả về tóm tắt báo cáo mới nhất theo từng mã
        summary = await repo.get_all_reports_summary()
        return [
            AnalysisReportSummaryItem(**item)
            for item in summary
        ]


@router.post("/trigger", response_model=AnalysisTriggerResponse)
async def trigger_analysis(
    request: AnalysisTriggerRequest,
):
    """
    Kích hoạt thủ công việc tạo báo cáo phân tích cho các mã được chỉ định.
    
    Chuyên viên có thể dùng để tạo hoặc tạo lại báo cáo theo yêu cầu.
    - symbols: ["*"] cho tất cả mã đang hoạt động, hoặc danh sách như ["VNM", "AAPL"]
    - force_regenerate: Nếu True, tạo lại ngay cả khi báo cáo đã tồn tại
    """
    logger.info(
        f"Manual trigger: symbols={request.symbols}, force_regenerate={request.force_regenerate}"
    )

    asyncio.create_task(
        _run_trigger_analysis_job(
            request.symbols,
            request.force_regenerate,
        )
    )

    return AnalysisTriggerResponse(
        symbols_requested=request.symbols if request.symbols != ["*"] else ["* (tất cả mã đang hoạt động)"],
        completed=0,
        failed=0,
        skipped=0,
        total=len(request.symbols)
    )


@router.get("/settings", response_model=AnalysisSchedulerSettingsResponse)
async def get_scheduler_settings(
    db: AsyncSession = Depends(get_feature_store_db)
):
    """
    Lấy cấu hình bộ lập lịch hiện tại cho việc tạo báo cáo phân tích.
    """
    repo = FeatureStoreRepository(db)
    settings = await repo.get_scheduler_settings()
    
    return AnalysisSchedulerSettingsResponse(
        enabled=settings.enabled,
        cron_expression=settings.cron_expression,
        symbol_filter=settings.symbol_filter,
        last_run_at=settings.last_run_at,
        updated_at=settings.updated_at
    )


@router.post("/settings", response_model=AnalysisSchedulerSettingsResponse)
async def update_scheduler_settings(
    request: AnalysisSchedulerSettingsRequest,
    db: AsyncSession = Depends(get_feature_store_db)
):
    """
    Cập nhật cấu hình bộ lập lịch cho việc tạo báo cáo phân tích.
    
    - enabled: Bật/tắt lập lịch
    - cron_expression: Biểu thức cron 5 trường chuẩn (ví dụ "0 6 * * 1-5" cho các ngày làm việc lúc 6 giờ sáng)
    - symbol_filter: Danh sách mã hoặc ["*"] cho tất cả mã đang hoạt động
    """
    repo = FeatureStoreRepository(db)
    settings = await repo.update_scheduler_settings(
        enabled=request.enabled,
        cron_expression=request.cron_expression,
        symbol_filter=request.symbol_filter
    )
    
    return AnalysisSchedulerSettingsResponse(
        enabled=settings.enabled,
        cron_expression=settings.cron_expression,
        symbol_filter=settings.symbol_filter,
        last_run_at=settings.last_run_at,
        updated_at=settings.updated_at
    )
