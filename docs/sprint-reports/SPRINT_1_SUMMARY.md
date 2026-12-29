# Báo cáo Tổng kết Sprint 1 — OISM

> **Dự án:** Omnichannel Inventory and Sales Management System (**OISM**)  
> **Repository:** https://github.com/TuanManh141021/XDPMHDT  
> **Jira Space:** `OISM` — *Sprint 1: Chốt Docs v1*  
> **Thời gian thực hiện:** `24/12/2026 – 29/12/2026` *(lệch nhẹ 1 ngày so với mốc dự kiến `28/12` do hoàn thiện review chéo & fix PR #4)*  
> **Mục tiêu Sprint:** Chốt toàn bộ tài liệu đặc tả & thiết kế v1 (UML 2.0, ERD, API Spec, Test Strategy) và dựng hoàn chỉnh nền tảng `.NET 8` Clean Architecture, Multi-tenant Isolation, Core Schema Migration & Auth/JWT/RBAC/Branch APIs.

---

## 1. Tổng kết kết quả công việc (10/10 Tasks)

| Mã Jira | Tên task | Phụ trách | Trạng thái | Đầu ra chính |
| :---: | :--- | :--- | :---: | :--- |
| **`OISM-11`** | `[DOC-01]` URS, Use Case, Glossary & khung RTM | Số 1 (Phạm Đăng Duy) | ✅ Done | URS, Glossary, 4 Use Case Diagrams, Use Case Specs (`UC01`..`UC29` gồm `UC24` & `UC29`), RTM khung (`30 FR + 11 NFR + 11 BR`) |
| **`OISM-12`** | `[DOC-02]` Architecture Design & ERD v1 | Số 2 (Thịnh Hưng) | ✅ Done | C4 Container (draw.io), Clean Arch 4 lớp, Multi-tenancy (`Shared DB + Shared Schema + TenantId`), Security/RBAC/SignalR/Hangfire, ERD PostgreSQL (`Sơ_Đồ_ERD.png`), Index/Locking/Append-Only |
| **`OISM-13`** | `[DOC-05]` Implementation Plan, Git Flow & khung User Guide | Số 3 (Phạm Tuấn Mạnh) | ✅ Done | Implementation Plan (`.pdf`/`.docx`), Master Report Template, UML 2.0 Deployment Diagram, Git Flow Diagram, `.github/pull_request_template.md`, khởi tạo repo GitHub (`main`/`develop` + Branch Ruleset) |
| **`OISM-14`** | `[DOC-03A]` Detailed Design (Auth, Prod, Inv, Cost) | Số 4 (`HN`) | ✅ Done | 4 UML Class, 5 Sequence, 3 Activity Diagrams + tổng hợp Design Patterns (LSP, Strategy/OCP, Factory, Domain Service, UoW) |
| **`OISM-15`** | `[DOC-03B]` Detailed Design (Order, Anti-Oversell, POS) | Số 5 (`NQ`) | ✅ Done | 3 UML Class, 2 State Machine (`Order`, `StockTransfer`), 4 Sequence (`FOR UPDATE`, Confirm/Cancel, POS Atomic, Hangfire `FOR UPDATE SKIP LOCKED`), Screen Flow & 2 Wireframes (`< 3 clicks`) |
| **`OISM-16`** | `[DOC-04]` API Specification v1 & Test Plan khung | Số 6 | ✅ Done *(áp dụng đồng bộ `OISM-17`)* | REST API 9 module (`/api/v1`), RFC 7807 `ProblemDetails`, `Idempotency-Key`, Webhook 3 sàn (Shopee/TikTok/Lazada), 5 nhóm Test Cases + code mẫu xUnit Flash Sale |
| **`OISM-17`** | `[DOC-REVIEW]` Cross-review chéo & Chốt Docs v1 | Số 1 (Phạm Đăng Duy) | ✅ Done | `GLOSSARY_OISM_v4.docx` (26 bảng, bỏ `SKUs`/`StockReservations`), `RTM_OISM_v5.docx` (điền đủ `API ID` & `Test Case ID` cho 52 dòng), `OISM_Docs_v1.docx` (chốt đồng bộ trước migration) |
| **`OISM-18`** | `[BE-01]` Khởi tạo `.NET 8` Clean Architecture & Docker PG | Số 3 (Phạm Tuấn Mạnh) | ✅ Merged (**PR #1**) | `OISM.sln` (4 project `.NET 8`), EF Core `8.0.11`, Npgsql `8.0.11`, Swagger JWT Bearer, `ProblemDetails`, `/health`, `/api/v1/system/ping`, `docker-compose.dev.yml`, `.env.example` |
| **`OISM-19`** | `[BE-02]` Multi-tenant Foundation & Global Query Filters | Số 2 (Thịnh Hưng / `DariusFoxHighTech`) | ✅ Merged (**PR #3**) | `OismClaimTypes`, `TenantProvider`, `TenantResolutionMiddleware` (RFC 7807 `401`), Fail-Closed Global Query Filter, `TenantSaveChangesInterceptor`, `UnitOfWork`, migration `InitialCoreSchema` (5 bảng lõi + composite AK), `OISM.IntegrationTests` (Testcontainers PG 16) |
| **`OISM-20`** | `[BE-03]` Auth, JWT/Refresh Token, RBAC & Branch CRUD | Số 6 (Nguyễn Hoàng Phi) | ✅ Merged (**PR #4**) | `POST /auth/register-tenant` (1 transaction), `login` (`tenantCode` + lockout 15p/5 lần sai), `refresh` (rotation), `logout`, `me`; `RBAC` policies (`Owner`/`Staff`/`Cashier`); `Branches` CRUD + visibility; `ValidationBehavior` + `GlobalExceptionHandler` RFC 7807; `OismClaimTypes` (`BranchIds`); migration `AddUserLockoutAndBranchPhone` |

---

## 2. Tổng hợp Pull Requests & Kiểm chứng kỹ thuật

| PR | Branch → Target | Commit chính | Build & Test |
| :---: | :--- | :--- | :--- |
| **#1** | `feat/OISM-18-init-clean-arch` → `develop` | `47c8c8a` (merged `6dc581a`) | `dotnet build OISM.sln` → `0 Warning / 0 Error`; smoke test `/health` (`Healthy`), `/api/v1/system/ping` (`200`), `/swagger/v1/swagger.json` OK |
| **#3** | `feat/OISM-19-multitenant-filter` → `develop` | `1716391` (merged `84a54b9`) | `dotnet build OISM.sln` → `0 Warning / 0 Error` (5/5 projects); `dotnet test` → `5/5 Passed` (Testcontainers PostgreSQL 16) |
| **#4** | `feat/OISM-20-auth-rbac-branches` → `develop` | `c58af48`, `a480195` (merged `9bdee15`) | `dotnet build OISM.sln` → `0 Warning / 0 Error` (5/5 projects); `0 conflict` với `develop` |

---

## 3. Các quyết định kiến trúc & chuẩn dữ liệu đã khóa (Docs v1 Freeze)

1. **Mô hình Multi-tenant:** *Shared Database, Shared Schema + `TenantId`* (không tạo schema riêng mỗi Tenant). `TenantId` chỉ lấy từ `TenantCode` khi login hoặc từ JWT claim sau xác thực — không nhận từ body/query/header.
2. **Tên bảng chuẩn (theo `OISM-12 v2` & `OISM-17`):** Dùng `ProductVariants` (không tách `SKUs`), theo dõi giữ hàng bằng `InventoryBalances.Reserved` (không tách `StockReservations`), `InventoryTransactions` dùng `Type` (`IN`/`OUT`) + `Reason` (`Purchase`, `Sale`, `Return`, `Transfer`, `Stocktake`, `Adjustment`), `ReferenceId` kiểu `varchar(100)` (`string?`).
3. **Bổ sung kỹ thuật từ `OISM-17`:**
   - `OrderItems.CostPrice` bắt buộc **`NULLABLE`** (chỉ snapshot khi đơn sang `Confirmed` / checkout POS).
   - Bổ sung `IdempotencyRecords` và `ChannelMappings` ở các Sprint nghiệp vụ; lỗi webhook dùng `WebhookEvents.Status = Failed`.
   - `AvgCost` trên `ProductVariants` là giá vốn bình quân **chung toàn Tenant**; `BalanceAfter` tính theo `(TenantId, BranchId, SkuId)`.
   - Phân quyền: `ListedPrice` & `inventory-valuation` **chỉ `Owner`**; `AvgCost`/`CostPrice` **ẩn hoàn toàn với `Staff` & `Cashier`**; `Webhook Simulator` cho `Owner` & `Staff`; `SignalR` thông báo đơn mới cho `Owner`/`Staff`/`Cashier` đúng `BranchIds`.
4. **Quy tắc JWT & Config thống nhất:** Section config **`Jwt`** (`Secret`, `Issuer`, `Audience`, `AccessTokenMinutes = 60`, `RefreshTokenDays = 7`); claims dùng `OismClaimTypes`: `TenantId`, `UserId`, `Role`, `BranchIds`.
5. **Thứ tự khóa chống deadlock:** `INSERT ... ON CONFLICT DO NOTHING` trước `SELECT ... FOR UPDATE`; luôn khóa `InventoryBalances` theo `(BranchId, SkuId) ASC`, rồi mới khóa `ProductVariants` (nếu có cập nhật `AvgCost`).

---

## 4. Điểm cần lưu ý & Tồn đọng nhỏ chuyển sang Sprint 2

- **Hoàn tất thao tác cuối Sprint 1:**
  - PR **#4 (`OISM-20`)** đã merge vào `develop` (`9bdee15`); kiểm tra chuyển thẻ `OISM-20` sang `Done` trên Jira nếu chưa chuyển.
  - Lưu lại ảnh chụp Swagger/Postman decoded JWT (`TenantId`, `UserId`, `Role`, `BranchIds`) làm bằng chứng cho báo cáo kiểm thử (`DOC-04` / Sprint 5).
- **Đồng bộ tài liệu & công cụ ở Sprint 2–5:**
  - Chốt phản hồi cuối của GV về phạm vi **AI Reorder Forecasting** (`FR-AI-01`).
  - Bổ sung các test case còn thiếu được `RTM v5` đánh dấu (`FR-PROD-01/03/04`, `FR-REP-02/03`, `TC-BR-06`, `TC-BR-11`, `TC-COGS-03` làm tròn `100,000.3333`).
  - Chuyển toàn bộ bộ Docs v1 lên **Overleaf Student** để theo dõi History theo từng thành viên.
  - Chuẩn bị **WSL 2 + Docker Desktop** trên máy dev của các thành viên chưa bật để chạy `docker-compose.dev.yml` và `Testcontainers`.

---

## 5. Điểm mạnh & Bài học kinh nghiệm (Sprint 1 Retrospective)

- **Điểm làm tốt:**
  - Thiết kế kỹ thuật cực kỳ chặt chẽ ngay từ đầu, bắt sớm nhiều lỗi biên quan trọng trước khi tạo migration (`OrderItems.CostPrice` nullable, `TenantCode` login, `ValidationBehavior`, `GlobalExceptionHandler`, `OismClaimTypes`).
  - Áp dụng đúng quy trình GitHub PR + review chéo + branch protection — PR #3 & #4 đều build `0 Warning / 0 Error` trước khi merge.
- **Cần cải thiện cho Sprint 2:**
  - Luôn **`git fetch && git checkout develop && git pull`** trước khi tách nhánh mới (tránh conflict như lần đầu của `OISM-19`).
  - Khi dùng AI hỗ trợ code, luôn cung cấp ngữ cảnh các file sẵn có trong `develop` & checklist `OISM-17` để tránh lệch convention.
  - Bám sát mốc bàn giao ngày nhỏ để tránh dồn việc sang ngày cuối Sprint.
