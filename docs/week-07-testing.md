# Báo cáo kiểm thử Tuần 07 — Hệ thống QTKD

## 1. Tổ chức project kiểm thử

Project `tests/QTKD.Tests/QTKD.Tests.csproj` (xUnit) tham chiếu `src/QTKD.Api/QTKD.Api.csproj` và tách thành 2 nhóm:
- **Unit Test (`UnitTests/ContractRulesUnitTests.cs`, `[Trait("Category", "Unit")]`):** Kiểm thử trực tiếp nghiệp vụ `CTR-01`, `CTR-02`, `CTR-03` và gửi lặp trên `ContractService` bằng EF Core InMemory (10 test cases).
- **Integration Test (`IntegrationTests/ContractWorkflowIntegrationTests.cs`, `[Trait("Category", "Integration")]`):** Dùng `WebApplicationFactory<Program>` gọi HTTP API thật và kiểm tra cả HTTP status, JSON response và dữ liệu thực tế trong PostgreSQL ở database kiểm thử riêng `qtkd_test_db` (8 test cases `TC01`–`TC08`).

## 2. Kết quả chạy `dotnet test`

- Lệnh thực thi: `dotnet test --no-restore --logger "trx;LogFileName=..\..\docs\test-results.trx" --verbosity normal`
- Kết quả: **18/18 Passed** (10 Unit Tests + 8 Integration Tests), 0 Failed, 0 Skipped.
- File kết quả TRX: [test-results.trx](test-results.trx)

## 3. Bảng kết quả tối thiểu TC01–TC08

| Mã test | Dữ liệu / thao tác | Kết quả mong đợi | Kết quả | Hình thức |
| --- | --- | --- | --- | --- |
| **TC01** | Tạo Customer hợp lệ (`POST /api/customers`) | Tạo được (`201`) và đọc lại từ DB (`GET` + query DB) | **Pass** | Tự động (Integration) |
| **TC02** | Tạo Customer thiếu thông tin bắt buộc | Bị từ chối (`400`), có thông báo `errors`, DB không thêm dòng | **Pass** | Tự động (Integration) |
| **TC03** | Sửa Contract ở `Draft` (`PUT /api/contracts/{id}`) | Thành công (`200`) khi dữ liệu hợp lệ, DB cập nhật đúng | **Pass** | Tự động (Integration + Unit) |
| **TC04** | Sửa Contract ở `PendingApproval` | Bị từ chối (`409 CTR-01`); dữ liệu trong DB giữ nguyên | **Pass** | Tự động (Integration + Unit) |
| **TC05** | Submit Contract thiếu điều kiện `CTR-02` | Bị từ chối (`400 CTR-02`); trạng thái vẫn là `Draft` | **Pass** | Tự động (Integration + Unit) |
| **TC06** | Submit Contract hợp lệ | Chuyển sang `PendingApproval` (`200`), DB lưu `PendingApproval` | **Pass** | Tự động (Integration + Unit) |
| **TC07** | Thử chuyển `Draft` thẳng `Approved` | Bị từ chối (`400`), trạng thái trong DB giữ nguyên `Draft` | **Pass** | Tự động (Integration + Unit) |
| **TC08** | Submit lặp một Contract | Trả `409 INVALID_SUBMIT_STATUS`, không cập nhật trùng (`UpdatedAt` giữ nguyên) | **Pass** | Tự động (Integration + Unit) |

## 4. Các tình huống đã kiểm thử bổ sung

Không phát hiện lỗi chức năng mới trong quá trình chạy bộ test Tuần 07 trên mã nguồn Tuần 06. Các tình huống biên đã được kiểm thử thêm trong Unit Test:
1. Sửa hợp đồng ở trạng thái `RevisionRequested` (`CTR-01` trường hợp hợp lệ) → thành công.
2. Submit hợp đồng chỉ có `AttachmentUrl` hợp lệ (`https://...`) mà không có `ServiceTerms` (`CTR-02`) → thành công.
3. Submit hợp đồng có khách hàng ở trạng thái `Suspended` (`CTR-02`) → bị từ chối `CTR-02`, trạng thái giữ nguyên `Draft`.
4. Gửi trường `status` trong JSON body của `ContractRequest` (`CTR-03`) → bị từ chối ngay ở bước deserialize (`JsonException` / HTTP `400`).
