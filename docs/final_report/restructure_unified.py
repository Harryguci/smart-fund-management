# -*- coding: utf-8 -*-
"""Restructure unified.md to match sample_final_report.md (3-chapter format)."""
import re
from pathlib import Path

path = Path(__file__).parent / "unified.md"
backup = Path(__file__).parent / "unified.md.bak"
text = path.read_text(encoding="utf-8")
if not backup.exists():
    backup.write_text(text, encoding="utf-8")


def extract(start_pat: str, end_pat: str | None = None, multiline: bool = False) -> str:
    flags = re.M | (re.S if multiline else 0)
    m = re.search(start_pat, text, flags)
    if not m:
        return ""
    start = m.start()
    if end_pat:
        m2 = re.search(end_pat, text[start + 1 :], flags)
        if m2:
            return text[start : start + 1 + m2.start()].strip()
    return text[start:].strip()


cover = """TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI
KHOA CÔNG NGHỆ THÔNG TIN
---------------o0o---------------

ĐỒ ÁN TỐT NGHIỆP
ĐỀ TÀI
HỆ THỐNG QUẢN LÝ QUỸ ĐẦU TƯ THÔNG MINH
TÍCH HỢP TRÍ TUỆ NHÂN TẠO

Giảng viên hướng dẫn : TS. Nguyễn Hiếu Cường
Sinh viên thực hiện : Chu Quang Huy
Lớp : CNTT3 – K62
Mã sinh viên : 211204440

Hà Nội, 2026
"""

thanks = extract(r"^## Lời cảm ơn", r"^## Danh mục").replace("## Lời cảm ơn", "LỜI CẢM ƠN")
figures_list = extract(r"^## Danh mục hình ảnh", r"^## Danh mục bảng").replace(
    "## Danh mục hình ảnh *(bổ sung số trang khi xuất Word)*", "DANH MỤC HÌNH ẢNH"
)
tables_list = extract(r"^## Danh mục bảng biểu", r"^## Tóm tắt").replace(
    "## Danh mục bảng biểu *(bổ sung số trang khi xuất Word)*", "DANH MỤC BẢNG BIỂU"
)
intro = extract(r"^# LỜI MỞ ĐẦU", r"^# CHƯƠNG 1")

ch1_11 = extract(r"^## 1\.1 Mục tiêu", r"^## 1\.2 ")
ch1_11 = re.sub(r"^### 1\.1\.4 Phương pháp.*?(?=^### 1\.1\.5|\Z)", "", ch1_11, flags=re.S | re.M)
ch1_11 = re.sub(r"^### 1\.1\.5 Cấu trúc báo cáo.*", "", ch1_11, flags=re.S | re.M)

ch1_12 = extract(r"^## 1\.2 Khảo sát", r"^## 1\.3 ")
ch1_13 = extract(r"^## 1\.3 Sơ đồ Use Case", r"^## 1\.4 Đặc tả chi tiết")
ch1_14_uc = extract(r"^## 1\.4 Đặc tả chi tiết Use Case", r"^## 1\.5 Công nghệ")
ch1_15 = extract(r"^## 1\.5 Công nghệ", r"^## 1\.6 ")
ch1_16 = extract(r"^## 1\.6 Cài đặt môi trường", r"^## 1\.7 ")
ch1_17 = extract(r"^## 1\.7 Kết luận chương 1", r"^# CHƯƠNG 2")

ch2_design = extract(r"^## Phần B — Thiết kế hệ thống", r"^# CHƯƠNG 3")
ch3_full = extract(r"^# CHƯƠNG 3:", r"^# KẾT LUẬN")
conclusion = extract(r"^# KẾT LUẬN", r"^# TÀI LIỆU THAM KHẢO")
refs = extract(r"^# TÀI LIỆU THAM KHẢO", r"\Z")

# Renumber Chapter 2
replacements = [
    ("## 2.6 Sơ đồ phân rã chức năng (BFD)", "## 2.1 Sơ đồ phân rã chức năng"),
    ("## 2.7 Đặc tả chi tiết các chức năng của hệ thống", "## 2.2 Đặc tả chi tiết các chức năng của hệ thống"),
    ("## 2.8 Biểu đồ tuần tự", "## 2.3 Biểu đồ tuần tự"),
    ("## 2.9 Mô hình thực thể (ERD)", "## 2.4 Mô hình thực thể (ERD)"),
    ("## 2.10 Đặc tả các thực thể", "## 2.5 Đặc tả các thực thể"),
    ("## 2.11 Thiết kế cơ sở dữ liệu tổng quan", "## 2.6 Thiết kế cơ sở dữ liệu tổng quan"),
]
for old, new in replacements:
    ch2_design = ch2_design.replace(old, new)

ch2_design = re.sub(r"^### 2\.6\.", "### 2.1.", ch2_design, flags=re.M)
ch2_design = re.sub(r"^### 2\.7\.", "### 2.2.", ch2_design, flags=re.M)
ch2_design = re.sub(r"^### 2\.8\.", "### 2.3.", ch2_design, flags=re.M)
ch2_design = re.sub(r"^### 2\.9\.", "### 2.4.", ch2_design, flags=re.M)
ch2_design = re.sub(r"^### 2\.10\.", "### 2.5.", ch2_design, flags=re.M)
ch2_design = re.sub(r"^### 2\.11\.", "### 2.6.", ch2_design, flags=re.M)

ch2_12 = extract(r"^## 2\.12 Kiến trúc hệ thống", r"^\*\*Kết chương 2:\*\*", multiline=True)
ch2_12 = ch2_12.replace(
    "## 2.12 Kiến trúc hệ thống (Technical Architecture)",
    "### 2.6.5 Kiến trúc triển khai hệ thống",
)
ch2_design = re.sub(
    r"^## 2\.12 Kiến trúc.*?\*\*Kết chương 2:\*\*.*?\n",
    ch2_12 + "\n\n",
    ch2_design,
    flags=re.S | re.M,
)
ch2_design = re.sub(r"^## Phần B — Thiết kế hệ thống.*?\n\n", "", ch2_design, flags=re.M)
ch2_design = re.sub(r"\*Các mục 2\.6–2\.12.*?\*\n\n", "", ch2_design)

fig_map = {
    "Hình 2.6": "Hình 2.1",
    "Hình 2.7": "Hình 2.2",
    "Hình 2.8": "Hình 2.3",
    "Hình 2.9": "Hình 2.4",
    "Hình 2.10": "Hình 2.5",
    "Hình 2.11": "Hình 2.6",
    "Hình 2.12": "Hình 2.7",
    "Hình 2.13": "Hình 2.8",
}
for old, new in fig_map.items():
    ch2_design = ch2_design.replace(old, new)

# Chapter 3 modules
m_env = extract(r"^## 3\.1 Môi trường", r"^## 3\.2")
m_setup = extract(r"^## 3\.2 Quy trình", r"^## 3\.3")
m31 = extract(r"^### 3\.3\.1 Module Định danh", r"^### 3\.3\.2")
m32 = extract(r"^### 3\.3\.2 Module Tuân thủ", r"^### 3\.3\.3")
m33 = extract(r"^### 3\.3\.3 Module Ví", r"^### 3\.3\.4")
m34 = extract(r"^### 3\.3\.4 Module Thị trường", r"^### 3\.3\.5")
m35 = extract(r"^### 3\.3\.5 Module Kế toán NAV", r"^### 3\.3\.6")
m36 = extract(r"^### 3\.3\.6 Module AI Intelligence", r"^### 3\.3\.7")
m37 = extract(r"^### 3\.3\.7 Giao diện người dùng", r"^### 3\.3\.8")
m38 = extract(r"^### 3\.3\.8 Xác thực qua Gateway", r"^## 3\.4")
m_test = extract(r"^## 3\.4 Kịch bản kiểm thử", r"^## 3\.7")
m_eval = extract(r"^## 3\.7 Đánh giá", r"^---\s*$")


def drop_first_heading(block: str) -> str:
    lines = block.splitlines()
    if lines and lines[0].startswith("#"):
        return "\n".join(lines[1:]).strip()
    return block.strip()


m_env = m_env.replace("## 3.1 Môi trường triển khai", "### Môi trường triển khai")
m_setup = m_setup.replace("## 3.2 Quy trình cài đặt và khởi động hệ thống", "### Quy trình khởi động")
m31b, m32b, m33b, m34b, m35b, m36b, m37b, m38b = map(
    drop_first_heading, [m31, m32, m33, m34, m35, m36, m37, m38]
)

ch3_new = f"""# CHƯƠNG 3: CÀI ĐẶT CHƯƠNG TRÌNH

Ở chương 3 này, em sẽ thực hiện cài đặt các module, cài đặt môi trường. Cùng với đó là mô tả các chức năng, người thực hiện, yêu cầu, thực thi các nhiệm vụ trên view trực tiếp.

{m_env}

{m_setup}

## 3.1 Các module về quản trị hệ thống

### 3.1.1 Module "Đăng ký" và "Đăng nhập"

{m31b}

### 3.1.2 Module "Tuân thủ" và "Kiểm toán"

{m32b}

### 3.1.3 Module "Xác thực qua API Gateway"

{m38b}

## 3.2 Các module về quản lý quỹ và giao dịch

### 3.2.1 Module "Giao dịch và thị trường"

{m34b}

### 3.2.2 Module "Tính NAV và báo cáo"

{m35b}

## 3.3 Các module về nhà đầu tư

### 3.3.1 Module "Ví, thanh toán và thông báo"

{m33b}

### 3.3.2 Module "Giao diện nhà đầu tư và quản trị"

{m37b}

## 3.4 Các module về trí tuệ nhân tạo

### 3.4.1 Module "Financial RAG, Sentiment và dự báo"

{m36b}

## 3.5 Đánh giá

{m_eval.replace('## 3.7 Đánh giá', '').strip()}

### 3.5.1 Kết quả kiểm thử

{m_test.replace('## 3.4 Kịch bản kiểm thử (Testing)', '#### Chiến lược kiểm thử').strip()}

**Kết luận:** Chương 3 đã trình bày quá trình cài đặt môi trường, xây dựng các module chức năng phần mềm, đặc biệt là triển khai các tính năng AI và tự động hóa NAV, đồng thời đánh giá các tiêu chí cốt lõi của hệ thống.
"""

ch1_13_merged = ch1_13 + "\n\n" + ch1_14_uc.replace("## 1.4 Đặc tả chi tiết Use Case (định dạng chuẩn)", "")
ch1_15 = ch1_15.replace("## 1.5 Công nghệ sử dụng", "## 1.4 Công nghệ sử dụng").replace("### 1.5.", "### 1.4.")
ch1_16 = ch1_16.replace("## 1.6 Cài đặt môi trường", "## 1.5 Cài đặt môi trường").replace("### 1.6.", "### 1.5.")
ch1_end = ch1_17.replace("## 1.7 Kết luận chương 1", "**Kết luận:**")

toc = """MỤC LỤC

LỜI CẢM ƠN
DANH MỤC HÌNH ẢNH
DANH MỤC BẢNG BIỂU
LỜI MỞ ĐẦU
CHƯƠNG 1: KHẢO SÁT VÀ PHÂN TÍCH ĐỀ TÀI
1.1 Mục tiêu và phạm vi của đồ án
1.2 Khảo sát hệ thống quản lý quỹ tương tự
1.3 Sơ đồ Usecase
1.4 Công nghệ sử dụng
1.5 Cài đặt môi trường
CHƯƠNG 2: THIẾT KẾ HỆ THỐNG
2.1 Sơ đồ phân rã chức năng
2.2 Đặc tả chi tiết các chức năng của hệ thống
2.3 Biểu đồ tuần tự
2.4 Mô hình thực thể (ERD)
2.5 Đặc tả các thực thể
2.6 Thiết kế cơ sở dữ liệu tổng quan
CHƯƠNG 3: CÀI ĐẶT CHƯƠNG TRÌNH
3.1 Các module về quản trị hệ thống
3.2 Các module về quản lý quỹ và giao dịch
3.3 Các module về nhà đầu tư
3.4 Các module về trí tuệ nhân tạo
3.5 Đánh giá
KẾT LUẬN
TÀI LIỆU THAM KHẢO
"""

out = f"""{cover}

{cover}

{thanks}

{toc}

{figures_list}

{tables_list}

{intro}

# CHƯƠNG 1: KHẢO SÁT VÀ PHÂN TÍCH ĐỀ TÀI

Chương đầu tiên của đồ án đặt ra các mục tiêu và yêu cầu cần có của hệ thống, phân tích quy trình nghiệp vụ quản lý quỹ thành viên để xây dựng các module phù hợp với bài toán.

{ch1_11}

{ch1_12}

{ch1_13_merged}

{ch1_15}

{ch1_16}

{ch1_end}

# CHƯƠNG 2: THIẾT KẾ HỆ THỐNG

Trong chương này, em sẽ thực hiện xây dựng hệ thống, đặc tả các chức năng, xây dựng cơ sở dữ liệu phục vụ cho các quy trình nghiệp vụ, yêu cầu đã đề ra cho đồ án này.

{ch2_design.strip()}

**Kết luận:** Tổng kết lại, ở chương 2, em đã xây dựng cơ sở dữ liệu và thực hiện mô tả các chức năng cần thiết của hệ thống. Cơ sở dữ liệu đã được cài đặt và đảm bảo khai báo đủ các ràng buộc như unique keys, khóa chính, khóa ngoại.

{ch3_new}

{conclusion.replace('# KẾT LUẬN VÀ KIẾN NGHỊ', '# KẾT LUẬN')}

{refs}
"""

path.write_text(out, encoding="utf-8")
print(f"Written {len(out.splitlines())} lines to unified.md (backup: unified.md.bak)")
