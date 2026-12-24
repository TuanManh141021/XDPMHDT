## Liên kết Jira
- Task: `[OISM-XX]` *(vd: `[OISM-19]`)*
- Link thẻ Jira: `https://hih964002.atlassian.net/browse/OISM-XX`

## Loại thay đổi
- [ ] `feat`: Tính năng mới
- [ ] `fix`: Sửa lỗi
- [ ] `refactor` / `docs` / `test` / `chore`

## Tóm tắt thay đổi
- 

## Cách kiểm thử (Bắt buộc)
- [ ] Đã build xanh local (`dotnet build` / `npm run build`)
- [ ] Đã chạy test liên quan (`dotnet test`) hoặc test thủ công qua Swagger / UI
- Đính kèm ảnh chụp Swagger / màn hình UI / log test (nếu có):

## Checklist tự kiểm (Bám chuẩn OISM-12 & Clean Architecture)
- [ ] Không commit `.env`, password, JWT secret, `bin/`, `obj/`, `node_modules/`
- [ ] Không nhận `TenantId` từ request body/query; không bypass `EF Core Global Query Filter` tùy tiện (`IgnoreQueryFilters()` phải ghi lý do rõ)
- [ ] Không `UPDATE` / `DELETE` bảng `InventoryTransactions` (Append-Only Ledger)
- [ ] Nếu động đến `InventoryBalances` / Order: dùng transaction ACID + khóa đúng thứ tự `(BranchId, SkuId)`
- [ ] Không trả `AvgCost` / `CostPrice` cho role `Staff` hoặc `Cashier`
- [ ] Phát sự kiện SignalR **sau khi** transaction DB commit thành công
- [ ] Tên Entity / Table / Enum / Endpoint khớp bộ Docs v1 đã chốt
