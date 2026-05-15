from datetime import datetime, timedelta
import sys
import types
from types import SimpleNamespace

import pytest

docx_module = types.ModuleType("docx")
docx_shared = types.ModuleType("docx.shared")
docx_enum = types.ModuleType("docx.enum")
docx_enum_text = types.ModuleType("docx.enum.text")
docx_enum_style = types.ModuleType("docx.enum.style")
docx_generator_module = types.ModuleType("app.services.docx_generator")
forecast_visualization_module = types.ModuleType("app.services.forecast_visualization")

docx_module.Document = object
docx_shared.Pt = lambda value: value
docx_shared.Inches = lambda value: value
docx_shared.RGBColor = lambda *values: values
docx_enum_text.WD_ALIGN_PARAGRAPH = SimpleNamespace(CENTER="CENTER", LEFT="LEFT")
docx_enum_style.WD_STYLE_TYPE = SimpleNamespace()

sys.modules.setdefault("docx", docx_module)
sys.modules.setdefault("docx.shared", docx_shared)
sys.modules.setdefault("docx.enum", docx_enum)
sys.modules.setdefault("docx.enum.text", docx_enum_text)
sys.modules.setdefault("docx.enum.style", docx_enum_style)


class _DocxReportGenerator:
    def __init__(self, symbol):
        self.symbol = symbol

    def generate(self, content, report_id, metadata=None, chart_paths=None):
        return None


docx_generator_module.DocxReportGenerator = _DocxReportGenerator
forecast_visualization_module.render_forecast_chart = lambda **kwargs: None

sys.modules.setdefault("app.services.docx_generator", docx_generator_module)
sys.modules.setdefault("app.services.forecast_visualization", forecast_visualization_module)

from app.services.analysis_agent import AnalysisAgentService


class StubRepo:
    def __init__(self, existing_report=None):
        self.existing_report = existing_report
        self.calls = []

    async def get_completed_analysis_report_for_date(self, symbol, report_date):
        self.calls.append((symbol, report_date))
        return self.existing_report


@pytest.mark.asyncio
async def test_skips_only_when_completed_report_exists_for_same_utc_date():
    existing_report = SimpleNamespace(
        status="completed",
        generated_at=datetime.utcnow(),
    )
    repo = StubRepo(existing_report=existing_report)
    service = AnalysisAgentService(repo)

    generated = False

    async def should_not_generate(symbol):
        nonlocal generated
        generated = True
        return SimpleNamespace(symbol=symbol)

    service.generate_forecast_report = should_not_generate

    result = await service.generate_report_for_symbol("BID")

    assert result is existing_report
    assert generated is False
    assert len(repo.calls) == 1


@pytest.mark.asyncio
async def test_generates_when_no_completed_report_exists_for_today():
    repo = StubRepo(existing_report=None)
    service = AnalysisAgentService(repo)

    generated_report = SimpleNamespace(
        status="completed",
        generated_at=datetime.utcnow() + timedelta(seconds=1),
    )

    async def generate(symbol):
        return generated_report

    service.generate_forecast_report = generate

    result = await service.generate_report_for_symbol("BID")

    assert result is generated_report
    assert len(repo.calls) == 1


@pytest.mark.asyncio
async def test_force_regenerate_bypasses_same_day_skip_check():
    existing_report = SimpleNamespace(
        status="completed",
        generated_at=datetime.utcnow(),
    )
    repo = StubRepo(existing_report=existing_report)
    service = AnalysisAgentService(repo)

    generated_report = SimpleNamespace(status="completed")

    async def generate(symbol):
        return generated_report

    service.generate_forecast_report = generate

    result = await service.generate_report_for_symbol("BID", force_regenerate=True)

    assert result is generated_report
    assert repo.calls == []
