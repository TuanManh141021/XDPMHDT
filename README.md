# OISM — Omnichannel Inventory and Sales Management System

> **Hệ thống Quản lý Bán hàng và Tồn kho Đa kênh**  
> Đồ án môn **Xây dựng phần mềm hướng đối tượng** (Agile / UML 2.0)  
> Thời gian: **24/12/2026 – 28/01/2027** (5 Sprints × 1 tuần)

## 1. Liên kết quản lý dự án
- **Jira Board / Backlog (`OISM`):** https://hih964002.atlassian.net/jira/software/projects/OISM/boards/2/backlog
- **GitHub Repository:** https://github.com/TuanManh141021/XDPMHDT

## 2. Kiến trúc & Công nghệ chính
- **Backend:** `.NET 8 Web API` — **Clean Architecture** 4 lớp (`Domain`, `Application`, `Infrastructure`, `WebApi`)
- **Database:** `PostgreSQL 16` — Multi-tenant **Shared Database, Shared Schema + `TenantId` + EF Core Global Query Filters**
- **Realtime & Background Jobs:** `SignalR` (push sau khi commit) & `Hangfire` (schema `hangfire`)
- **Frontend:** `ReactJS` Admin Dashboard + `ReactJS PWA` POS (Barcode Scan, Browser Print API, `< 3 clicks`)
- **DevOps / Testing:** `Docker Compose`, `GitHub Actions CI/CD`, `xUnit`, `Testcontainers PostgreSQL` (coverage Core ≥ 80%, Flash Sale 50 concurrent orders)

## 3. Cấu trúc thư mục dự kiến (theo `OISM-12`)
```text
XDPMHDT/
├── src/                        # Backend .NET 8 (OISM-18: 26/12)
│   ├── OISM.Domain/            # Entities, Value Objects, COGS, State Machine
│   ├── OISM.Application/       # Use Cases (MediatR), DTOs, FluentValidation
│   ├── OISM.Infrastructure/    # EF Core, Npgsql, JWT, SignalR, Hangfire
│   └── OISM.WebApi/            # Controllers (/api/v1), Middleware, Swagger
├── frontend/                   # ReactJS (Sprint 2 -> Sprint 4)
│   ├── admin-web/              # Admin Dashboard SPA
│   └── pos-pwa/                # PWA POS cho Cashier
├── tests/                      # Unit & Integration Tests (Testcontainers PG)
├── docker/                     # Dockerfile & docker-compose.yml
├── docs/                       # Tài liệu thiết kế (DOC-01..DOC-05)
├── .github/
│   └── pull_request_template.md
├── .gitignore
└── README.md
```

## 4. Quy trình Git Flow & Review Code (BẮT BUỘC)
1. **Cấm push trực tiếp** lên `main` và `develop`.
   - `main`: bản ổn định để demo / nộp giảng viên (tag `v1.0` ở Sprint 5).
   - `develop`: nhánh tích hợp chung hằng ngày.
2. **Tách nhánh từ `develop`** có gắn mã Jira `OISM-xx`:
   - Tính năng: `feat/OISM-19-multitenant-filter`
   - Sửa lỗi: `fix/OISM-20-jwt-refresh`
   - Tài liệu / Test: `docs/OISM-13-plan`, `test/OISM-24-flash-sale`
3. **Commit message** bắt buộc chứa mã Jira:
   - Ví dụ: `feat(OISM-19): add EF Core global query filter`
4. **Mở Pull Request (PR) vào `develop`** (tiêu đề: `[OISM-xx] Mô tả ngắn`):
   - Dán link PR vào comment của đúng thẻ `OISM-xx` trên Jira.
   - Bắt buộc có **≥ 1 Approval** từ thành viên khác + **CI xanh** mới được **Squash and merge**.
   - Các PR lõi (`Multi-tenant`, `InventoryTransactions`, `COGS`, `DB Locking`) nên có **2 người review**.

## 5. Chạy thử local (Backend .NET 8 + PostgreSQL 16)
1. Copy file cấu hình mẫu (đều đã nằm trong `.gitignore`, **không commit** mật khẩu thật):
   ```cmd
   copy .env.example .env
   copy src\OISM.WebApi\appsettings.Development.json.example src\OISM.WebApi\appsettings.Development.json
   ```
2. Khởi chạy PostgreSQL 16 bằng Docker Compose:
   ```cmd
   docker compose --env-file .env -f docker/docker-compose.dev.yml up -d
   ```
3. Build và chạy Backend API:
   ```cmd
   dotnet restore OISM.sln
   dotnet build OISM.sln
   dotnet run --project src/OISM.WebApi/OISM.WebApi.csproj
   ```
   - Swagger UI: `https://localhost:<port>/swagger` (hoặc `http://localhost:<port>/swagger`)
   - Health check: `/health`
   - System ping: `/api/v1/system/ping`

## 6. Quy tắc kỹ thuật sống còn (đồng bộ `OISM-12`)
- **Không commit** file `.env`, password, JWT secret, connection string, `bin/`, `obj/`, `node_modules/`.
- **Tenant Isolation:** `TenantId` chỉ lấy từ JWT claim, không nhận từ body/query; hạn chế `IgnoreQueryFilters()` và phải có review.
- **Append-Only Ledger:** Tuyệt đối **không `UPDATE` / `DELETE`** bảng `InventoryTransactions`.
- **Anti-Oversell Locking:** Khóa `InventoryBalances` bằng `SELECT ... FOR UPDATE` theo thứ tự `(BranchId, SkuId)` tăng dần trong transaction ACID.
- **RBAC:** Không trả `AvgCost` / `CostPrice` cho role `Staff` và `Cashier`.
- **SignalR:** Chỉ phát sự kiện sau khi DB transaction commit thành công.
