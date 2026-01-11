# Tech Stack will use in the SFMS project.

```
API Gateway        : YARP
ABP Services       : Identity, Investor, Admin
Core Services      : ASP.NET Core Minimal API
Communication      : gRPC + MassTransit
Auth               : ABP Identity / Duende
Database           : PostgreSQL
Event Bus          : RabbitMQ
Observability      : OpenTelemetry
Cloud              : Kubernetes + .NET Aspire
```

# Nên sử dụng ABP framework và Minimal API khi nào

Dưới đây là **mô tả hướng dẫn mang tính kiến trúc (Architecture Guideline)** dùng để **quyết định service nào nên dùng ABP Framework và service nào nên dùng Minimal API** trong dự án **Smart Fund Management System (SFMS)**.
Nội dung này có thể **đưa trực tiếp vào tài liệu kiến trúc / ADR / Technical Design Document**.

---

🎯 Guideline: Sử dụng ABP Framework vs Minimal API trong SFMS

## 1. Mục tiêu của Guideline

SFMS là một hệ thống **Fintech quy mô enterprise**, bao gồm:

- Nhiều module nghiệp vụ phức tạp
- Yêu cầu cao về **bảo mật, audit, compliance**
- Đồng thời có các service **tính toán tài chính hiệu năng cao**

Do đó, **không áp dụng một framework duy nhất cho toàn bộ hệ thống**, mà sử dụng **chiến lược Hybrid Architecture**:

> **ABP Framework cho Business & Governance Services** > **Minimal API cho Core Financial & High-Performance Services**

---

## 2. Khi NÊN sử dụng **ABP Framework**

### 2.1 Nguyên tắc sử dụng ABP

Sử dụng **ABP Framework** cho các service có đặc điểm:

- Business-driven
- User-centric
- Governance & Compliance nặng
- CRUD + Workflow là chủ đạo
- Yêu cầu nhiều infrastructure cross-cutting

---

### 2.2 Các tiêu chí kỹ thuật phù hợp với ABP

| Tiêu chí                     | Mô tả                                |
| ---------------------------- | ------------------------------------ |
| **Identity & Authorization** | Role, Permission, Policy phức tạp    |
| **Audit & Compliance**       | Bắt buộc audit log, lịch sử thay đổi |
| **Multi-tenancy**            | Nhiều công ty / quỹ đầu tư           |
| **Workflow nghiệp vụ**       | Approval, rule-based                 |
| **CRUD chiếm tỷ trọng lớn**  | Quản lý dữ liệu nghiệp vụ            |
| **Time-to-market**           | Cần phát triển nhanh, chuẩn hóa      |

---

### 2.3 Các service trong SFMS NÊN dùng ABP

```text
✔ Identity / IAM Service
✔ Investor Management Service
✔ Administration Service
✔ Compliance & Risk Rules Service
✔ Back-office API
✔ Configuration / Master Data Service
```

---

### 2.4 Lý do chọn ABP cho các service này

- ABP cung cấp sẵn:

  - Permission Management
  - Audit Logging
  - Soft Delete
  - Multi-tenancy
  - Distributed Event Bus

- Giảm rất nhiều **boilerplate code**
- Phù hợp với **Fintech governance**

📌 **Lưu ý quan trọng**
ABP service nên được thiết kế ở mức **Bounded Context lớn**, không chia quá nhỏ.

---

## 3. Khi NÊN sử dụng **ASP.NET Core Minimal API**

### 3.1 Nguyên tắc sử dụng Minimal API

Sử dụng **Minimal API** cho các service:

- Compute-intensive
- Performance-critical
- Stateless
- Event-driven
- Giao tiếp chủ yếu nội bộ

---

### 3.2 Các tiêu chí kỹ thuật phù hợp với Minimal API

| Tiêu chí                  | Mô tả                        |
| ------------------------- | ---------------------------- |
| **Hiệu năng cao**         | Low latency, high throughput |
| **Tính toán phức tạp**    | NAV, portfolio valuation     |
| **Ít hoặc không CRUD**    | Logic xử lý chiếm đa số      |
| **Stateless**             | Scale horizontal             |
| **gRPC / Event-first**    | Không thiên về REST          |
| **Dễ tối ưu & kiểm soát** | Ít abstraction               |

---

### 3.3 Các service trong SFMS NÊN dùng Minimal API

```text
✔ NAV Calculation Service
✔ Portfolio Valuation Engine
✔ Transaction Processing Service
✔ Market Data Aggregation Service
✔ Predictive Analytics Gateway
✔ AI Integration Service (Adapter)
```

---

### 3.4 Lý do chọn Minimal API

- Overhead thấp
- Kiểm soát hoàn toàn pipeline
- Dễ tối ưu memory & concurrency
- Phù hợp với:

  - gRPC
  - Dapper
  - In-memory compute
  - Event-driven processing

---

## 4. Những trường hợp KHÔNG nên dùng ABP

Không sử dụng ABP cho các service:

- Tính toán thời gian thực
- Xử lý dữ liệu thị trường liên tục
- Internal service không có user-facing
- gRPC-only service

📌 Ví dụ:

```text
✖ NAV Realtime Engine
✖ Market Price Stream Processor
✖ AI Model Inference Core
```

---

## 5. Nguyên tắc giao tiếp giữa ABP và Minimal API Services

### 5.1 Communication Pattern

| Loại            | Công nghệ            |
| --------------- | -------------------- |
| Sync (internal) | gRPC                 |
| Async           | RabbitMQ / Kafka     |
| External        | REST qua API Gateway |

---

### 5.2 Boundary rõ ràng

- ABP **KHÔNG gọi trực tiếp DB** của Minimal API service
- Giao tiếp **chỉ qua contract (proto / event)**
- ABP quản lý:

  - User
  - Permission
  - Workflow

- Minimal API quản lý:

  - Business core logic
  - Financial computation

---

## 6. Decision Table (Dùng cho Architecture Review)

| Câu hỏi                            | Nếu trả lời “Có” → |
| ---------------------------------- | ------------------ |
| Có cần audit log không?            | ABP                |
| Có cần role / permission phức tạp? | ABP                |
| Có cần multi-tenant?               | ABP                |
| Có tính toán nặng?                 | Minimal API        |
| Có yêu cầu latency thấp?           | Minimal API        |
| gRPC là giao thức chính?           | Minimal API        |

---

## 7. Kết luận kiến trúc

> **SFMS áp dụng chiến lược Hybrid Framework**
>
> - **ABP Framework**: Business, Governance, Compliance
> - **Minimal API**: Core Financial Engine, AI, Performance-critical services

Cách tiếp cận này:

- Đảm bảo **chuẩn Fintech**
- Dễ mở rộng
- Tối ưu hiệu năng
- Tránh over-engineering
