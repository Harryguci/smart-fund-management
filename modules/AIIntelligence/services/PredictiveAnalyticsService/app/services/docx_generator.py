"""Tiện ích chuyển báo cáo phân tích AI (Markdown) sang định dạng .docx."""

import os
import logging
import re
from datetime import datetime
from typing import Optional

from docx import Document
from docx.shared import Pt, Inches, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.style import WD_STYLE_TYPE

from app.core.config import settings

logger = logging.getLogger(__name__)


class DocxReportGenerator:
    """Tạo file .docx có định dạng từ nội dung báo cáo phân tích."""

    def __init__(self, symbol: str):
        self.symbol = symbol.upper()
        self.base_dir = os.path.join(settings.REPORTS_DIR, self.symbol)

    def generate(
        self,
        content: str,
        report_id: int,
        metadata: Optional[dict] = None,
        chart_paths: Optional[list[str]] = None
    ) -> Optional[str]:
        """
        Convert Markdown content to .docx and return the file path.
        
        Args:
            content: The Markdown report content
            report_id: Database ID of the report (used in filename)
            metadata: Optional dict with sentiment_score, rsi, etc.
            chart_paths: Optional list of file paths to chart images to embed
            
        Returns:
            Absolute path to the generated .docx file, or None on failure.
        """
        try:
            os.makedirs(self.base_dir, exist_ok=True)
            
            timestamp = datetime.utcnow().strftime("%Y%m%d_%H%M%S")
            filename = f"{timestamp}_{report_id}.docx"
            filepath = os.path.join(self.base_dir, filename)

            doc = Document()

            # Cấu hình kiểu mặc định
            style = doc.styles['Normal']
            font = style.font
            font.name = 'Calibri'
            font.size = Pt(11)
            font.color.rgb = RGBColor(0x33, 0x33, 0x33)

            # Tiêu đề
            title = doc.add_heading("Báo cáo phân tích AI SmartFund", level=0)
            title.alignment = WD_ALIGN_PARAGRAPH.CENTER
            doc.add_paragraph("")

            # Phụ đề với mã và ngày
            subtitle = doc.add_paragraph()
            subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
            run = subtitle.add_run(f"{self.symbol} - {datetime.utcnow().strftime('%d/%m/%Y')}")
            run.font.size = Pt(14)
            run.font.color.rgb = RGBColor(0x55, 0x55, 0x55)
            doc.add_paragraph("")

            # Khối metadata
            if metadata:
                meta_para = doc.add_paragraph()
                meta_para.alignment = WD_ALIGN_PARAGRAPH.LEFT
                run = meta_para.add_run("Thông tin báo cáo")
                run.bold = True
                run.font.size = Pt(10)
                
                meta_table = doc.add_table(rows=1, cols=2)
                meta_table.style = 'Light Shading Accent 1'
                meta_table.autofit = True
                
                if metadata.get("sentiment_score") is not None:
                    row = meta_table.add_row()
                    row.cells[0].text = "Điểm tâm lý"
                    row.cells[1].text = f"{metadata['sentiment_score']:.2f}"
                
                if metadata.get("rsi") is not None:
                    row = meta_table.add_row()
                    row.cells[0].text = "RSI (14)"
                    row.cells[1].text = f"{metadata['rsi']:.1f}"
                
                if metadata.get("model_version"):
                    row = meta_table.add_row()
                    row.cells[0].text = "Phiên bản mô hình"
                    row.cells[1].text = metadata["model_version"]

                if metadata.get("llm_provider"):
                    row = meta_table.add_row()
                    row.cells[0].text = "LLM provider"
                    row.cells[1].text = str(metadata["llm_provider"])

                summary_rows = metadata.get("horizon_summary_table") or []
                if summary_rows:
                    doc.add_paragraph("")
                    sum_heading = doc.add_paragraph()
                    run = sum_heading.add_run("Tóm tắt dự báo đa khung thời gian")
                    run.bold = True
                    sum_table = doc.add_table(rows=1, cols=5)
                    sum_table.style = 'Light Shading Accent 1'
                    hdr = sum_table.rows[0].cells
                    hdr[0].text = "Khung"
                    hdr[1].text = "Ngày"
                    hdr[2].text = "Mục tiêu"
                    hdr[3].text = "% Δ"
                    hdr[4].text = "Mô hình"
                    for row_data in summary_rows:
                        row = sum_table.add_row()
                        row.cells[0].text = str(row_data.get("tier", ""))
                        row.cells[1].text = str(row_data.get("horizon_days", ""))
                        tp = row_data.get("target_price")
                        row.cells[2].text = f"{tp:,.2f}" if tp is not None else "N/A"
                        cp = row_data.get("change_pct")
                        row.cells[3].text = f"{cp:+.2f}%" if cp is not None else "N/A"
                        row.cells[4].text = str(row_data.get("model_version", ""))
                
                doc.add_paragraph("")

            # Phân tích và thêm nội dung Markdown
            if chart_paths:
                chart_heading = doc.add_paragraph()
                chart_heading.alignment = WD_ALIGN_PARAGRAPH.LEFT
                run = chart_heading.add_run("Biểu đồ dự báo")
                run.bold = True
                run.font.size = Pt(10)

                tier_labels = metadata.get("chart_paths_by_tier") if metadata else None
                if tier_labels:
                    for tier, path in tier_labels.items():
                        if not path or not os.path.exists(path):
                            continue
                        try:
                            tier_title = doc.add_paragraph()
                            tier_title.add_run(f"Khung {tier}").bold = True
                            doc.add_picture(path, width=Inches(6.5))
                        except Exception as e:
                            logger.warning("Failed to embed tier chart %s: %s", path, e)
                    compare = metadata.get("compare_chart_path") if metadata else None
                    if compare and os.path.exists(compare):
                        try:
                            cmp_title = doc.add_paragraph()
                            cmp_title.add_run("So sánh 3 khung thời gian").bold = True
                            doc.add_picture(compare, width=Inches(6.5))
                        except Exception as e:
                            logger.warning("Failed to embed compare chart: %s", e)
                else:
                    for chart_path in chart_paths:
                        if not chart_path or not os.path.exists(chart_path):
                            continue
                        try:
                            doc.add_picture(chart_path, width=Inches(6.5))
                            caption = doc.add_paragraph()
                            caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
                            caption_run = caption.add_run(os.path.basename(chart_path))
                            caption_run.italic = True
                            caption_run.font.size = Pt(8)
                        except Exception as e:
                            logger.warning("Failed to embed chart %s: %s", chart_path, e)
                doc.add_paragraph("")

            self._add_markdown_content(doc, content)

            # Chân trang
            doc.add_paragraph("")
            footer_para = doc.add_paragraph()
            footer_para.alignment = WD_ALIGN_PARAGRAPH.CENTER
            run = footer_para.add_run(
                "Tuyên bố miễn trừ trách nhiệm: Báo cáo này được tạo bởi SmartFund AI Agent chỉ nhằm mục đích tham khảo. "
                "Nó không cấu thành khuyến nghị đầu tư."
            )
            run.font.size = Pt(8)
            run.font.color.rgb = RGBColor(0x99, 0x99, 0x99)
            run.italic = True

            doc.save(filepath)
            logger.info(f"Đã lưu báo cáo DOCX tại {filepath}")
            return filepath

        except Exception as e:
            logger.error(f"Không thể tạo DOCX cho {self.symbol}: {e}", exc_info=True)
            return None

    def _add_markdown_content(self, doc: Document, content: str) -> None:
        """Parse simple Markdown and add formatted elements to the document."""
        lines = content.split("\n")
        
        for line in lines:
            stripped = line.strip()
            
            if not stripped:
                doc.add_paragraph("")
                continue

            # Các cấp tiêu đề
            if stripped.startswith("### "):
                doc.add_heading(stripped[4:], level=3)
            elif stripped.startswith("## "):
                doc.add_heading(stripped[3:], level=2)
            elif stripped.startswith("# "):
                doc.add_heading(stripped[2:], level=1)

            # Gạch đầu dòng
            elif stripped.startswith("- ") or stripped.startswith("* "):
                p = doc.add_paragraph(stripped[2:], style='List Bullet')

            # Danh sách đánh số
            elif re.match(r"^\d+\.\s", stripped):
                text = re.sub(r"^\d+\.\s", "", stripped)
                doc.add_paragraph(text, style='List Number')

            # Chữ đậm (bọc trong **)
            elif "**" in stripped:
                p = doc.add_paragraph()
                parts = re.split(r"(\*\*[^*]+\*\*)", stripped)
                for part in parts:
                    if part.startswith("**") and part.endswith("**"):
                        run = p.add_run(part[2:-2])
                        run.bold = True
                    else:
                        p.add_run(part)

            # Đoạn văn thường
            else:
                doc.add_paragraph(stripped)
