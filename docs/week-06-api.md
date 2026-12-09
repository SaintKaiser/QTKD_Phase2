# API và demo Tuần 06

Tuần 06 sử dụng các bảng `customers`, `contracts`, `price_lists` và `price_items` từ Tuần 05. Chạy API theo [README](../README.md). Request mẫu nằm trong [QTKD.Api.http](../src/QTKD.Api/QTKD.Api.http) và trên Swagger ở `/swagger` khi chạy môi trường Development.

## Danh sách API

| Phương thức và đường dẫn | Request | Phản hồi thành công |
| --- | --- | --- |
| `GET /api/customers` | | `200` danh sách Customer |
| `GET /api/customers/{id}` | | `200` Customer |
| `POST /api/customers` | Customer | `201` Customer kèm `Location` |
| `PUT /api/customers/{id}` | Customer | `200` Customer đã cập nhật |
| `GET /api/contracts/{id}` | | `200` Contract |
| `POST /api/contracts` | Contract | `201` Contract ở `Draft` kèm `Location` |
| `PUT /api/contracts/{id}` | Contract | `200` Contract đã cập nhật |
| `POST /api/contracts/{id}/submit` | Body trống | `200` Contract ở `PendingApproval` |
| `GET /api/price-lists` | | `200` danh sách PriceList |
| `GET /api/price-lists/{id}` | | `200` PriceList |
| `POST /api/price-lists` | PriceList | `201` PriceList ở `Draft`, version 1, kèm `Location` |
| `GET /api/price-lists/{id}/items` | | `200` danh sách PriceItem của PriceList |
| `GET /api/price-lists/{id}/items/{itemId}` | | `200` PriceItem thuộc đúng PriceList |
| `POST /api/price-lists/{id}/items` | PriceItem | `201` PriceItem kèm `Location` |

`PUT` gửi lại toàn bộ trường có thể nhập. Các request gửi ngày theo `YYYY-MM-DD`. Giá trị ngày trong phản hồi có dạng timestamp UTC để tương thích với API đọc của Tuần 05.

### Customer

```json
{"customerCode":"KH-T6-001","name":"Công ty Minh Phát Demo","status":"Active"}
```

```json
{"id":3,"customerCode":"KH-T6-001","name":"Công ty Minh Phát Demo","taxCode":null,"address":null,"representative":null,"contactInfo":null,"status":"Active","createdAt":"2026-12-04T01:00:00Z"}
```

`customerCode` và `name` là bắt buộc. Trạng thái nhận `Active` hoặc `Suspended`, mặc định `Active` khi bỏ qua. Có thể gửi thêm `taxCode`, `address`, `representative` và `contactInfo`.

### Contract

```json
{"contractNo":"HD-T6-001","customerId":3,"title":"Hợp đồng demo Tuần 06","startDate":"2026-12-01","endDate":"2027-12-31","contractValue":50000000}
```

Phản hồi `201` sau khi tạo. Phản hồi từ `PUT` và submit có cùng cấu trúc.

```json
{"id":2,"contractNo":"HD-T6-001","customerId":3,"customerCode":"KH-T6-001","customerName":"Công ty Minh Phát Demo","title":"Hợp đồng demo Tuần 06","startDate":"2026-12-01T00:00:00Z","endDate":"2027-12-31T00:00:00Z","contractValue":50000000,"paymentTerms":null,"serviceTerms":null,"attachmentUrl":null,"status":"Draft","createdAt":"2026-12-04T01:00:00Z","updatedAt":"2026-12-04T01:00:00Z"}
```

Hợp đồng tham chiếu khách hàng đang hoạt động. Ngày kết thúc bằng hoặc sau ngày bắt đầu. Có thể gửi thêm `paymentTerms`, `serviceTerms` và `attachmentUrl`. Để bổ sung hồ sơ, gửi lại request hợp đồng qua `PUT` với `"serviceTerms":"Vận chuyển và lưu kho container"`.

### PriceList và PriceItem

```json
{"code":"BG-T6-001","name":"Bảng giá demo","customerId":3,"contractId":2,"serviceGroup":"Logistics","effectiveDate":"2026-12-01","expiryDate":"2027-12-31"}
```

```json
{"id":2,"code":"BG-T6-001","name":"Bảng giá demo","customerId":3,"contractId":2,"serviceGroup":"Logistics","effectiveDate":"2026-12-01T00:00:00Z","expiryDate":"2027-12-31T00:00:00Z","version":1,"status":"Draft"}
```

Bảng giá phải có mã, tên, ngày bắt đầu và ít nhất một phạm vi qua `customerId`, `contractId` hoặc `serviceGroup` theo PRC-01. Nếu có cả khách hàng và hợp đồng, hợp đồng phải thuộc khách hàng đó. Ngày hết hiệu lực là tùy chọn. Nếu có, ngày này bằng hoặc sau ngày bắt đầu theo PRC-02.

```json
{"serviceCode":"LIFT20-T6","serviceName":"Bốc xếp container 20ft","unit":"Container","unitPrice":850000,"currency":"VND"}
```

```json
{"id":3,"priceListId":2,"serviceCode":"LIFT20-T6","serviceName":"Bốc xếp container 20ft","unit":"Container","unitPrice":850000,"currency":"VND"}
```

API lấy `priceListId` từ URL và kiểm tra bảng giá tồn tại. Đơn giá phải dương, có tối đa 16 chữ số nguyên và 2 chữ số thập phân. Mã dịch vụ là duy nhất trong một bảng giá. `currency` mặc định là `VND`.

### Phản hồi lỗi

Các API ghi trả `400` khi dữ liệu sai, `404` khi tài nguyên đích không tồn tại và `409` khi trạng thái xung đột, mã bị trùng hoặc bản ghi thay đổi trong lúc ghi. Các lỗi nghiệp vụ dùng `ProblemDetails` với `status`, `title`, `detail` và `code`. Lỗi kiểm tra JSON hoặc trường bắt buộc của ASP.NET Core dùng `ValidationProblemDetails` với trường `errors`.

Ví dụ `400` khi gửi hợp đồng thiếu nội dung.

```json
{
  "status": 400,
  "title": "Không thể thực hiện yêu cầu.",
  "detail": "Cần có điều khoản dịch vụ hoặc đường dẫn HTTP(S) hợp lệ đến tệp đính kèm.",
  "code": "CTR-02"
}
```

## Đối chiếu US03 và quy tắc hợp đồng

| Yêu cầu | Điều kiện và kết quả | Đoạn xử lý |
| --- | --- | --- |
| US03 | Gửi hợp đồng đang ở `Draft`. Hợp lệ trả `200` và lưu `PendingApproval`. ID sai trả `404`. Trạng thái khác `Draft` trả `409`. | [`ContractsController.Submit`](../src/QTKD.Api/Controllers/ContractsController.cs), [`ContractService.SubmitAsync`](../src/QTKD.Api/Application/Services/ContractService.cs) |
| CTR-01 | Cho sửa `Draft` hoặc `RevisionRequested`. Sửa sau khi gửi trả `409` với mã `CTR-01`. | [`ContractService.UpdateAsync`](../src/QTKD.Api/Application/Services/ContractService.cs) |
| CTR-02 | Kiểm tra khách hàng đang hoạt động, khoảng ngày hợp lệ và ít nhất một nội dung hoặc tệp theo giả định demo. Nếu thiếu, trả `400` với mã `CTR-02` và giữ nguyên hợp đồng. | [`ContractService.SubmitAsync`](../src/QTKD.Api/Application/Services/ContractService.cs) |
| CTR-03 | Tạo hợp đồng ở `Draft`. Request tạo/sửa chứa `status` trả `400`. Submit chỉ chuyển sang `PendingApproval`. | [`ContractRequest`](../src/QTKD.Api/Application/DTOs/WriteRequests.cs), [`ContractService`](../src/QTKD.Api/Application/Services/ContractService.cs) |
| Gửi lặp | Gửi lần hai trả `409` với mã `INVALID_SUBMIT_STATUS`. Nếu hai request cùng đọc `Draft`, lần ghi thua trả `409` với mã `CONCURRENT_UPDATE`. | [`ContractService.SubmitAsync`](../src/QTKD.Api/Application/Services/ContractService.cs), [`QtkdDbContext`](../src/QTKD.Api/Infrastructure/Data/QtkdDbContext.cs) |

**Giả định demo.** Tệp `QTKD_DATH.pdf` mô tả CTR-02 ở mức ít nhất một tệp hoặc hạng mục nội dung. Bản demo xem `serviceTerms` có nội dung hoặc `attachmentUrl` đúng cú pháp URL HTTP(S) là đủ. Cần đối chiếu lại với Acceptance Criteria Phase 1 của nhóm để xác nhận loại tệp, danh sách nội dung và yêu cầu kiểm tra tệp thực tế.

**Giới hạn.** Submit được mô phỏng bằng một lần cập nhật trạng thái và thời điểm cập nhật trong PostgreSQL. Phân công người duyệt, lịch sử phê duyệt, duyệt lại từ `RevisionRequested` và tải tệp thuộc các bước mở rộng. Các rule về chồng hiệu lực, thay thế phiên bản và bảng giá đã dùng cho thanh toán thuộc phạm vi quản lý vòng đời bảng giá đầy đủ.

## Chạy demo

1. Tạo khách hàng và dùng ID trả về để tạo hợp đồng nháp chưa có `serviceTerms` hoặc `attachmentUrl`.
2. Gửi hợp đồng, kiểm tra `400 CTR-02`, rồi đọc lại để thấy hợp đồng vẫn ở `Draft`.
3. Cập nhật hợp đồng với `serviceTerms` và gửi lại. Kiểm tra `200 PendingApproval`.
4. Gửi thêm lần nữa và thử cập nhật hợp đồng. Cả hai thao tác trả `409`.
5. Đối chiếu PostgreSQL bằng mã hợp đồng đã dùng.

```sql
SELECT c."ContractNo", cu."CustomerCode", c."Status", c."ServiceTerms", c."UpdatedAt"
FROM contracts c
JOIN customers cu ON cu."Id" = c."CustomerId"
WHERE c."ContractNo" = 'HD-T6-001';
```

## Kết quả chạy thực tế

Đã áp dụng migration Tuần 05 trên cơ sở dữ liệu PostgreSQL tạm, chạy API và đối chiếu hợp đồng trong bảng `contracts`. Đã kiểm tra thêm gửi đồng thời (một `200`, một `409`), sửa ở `RevisionRequested`, gửi khi khách hàng bị tạm ngưng, tạo PriceList sai phạm vi/ngày và thêm PriceItem sai đơn giá hoặc sai liên kết. [Ảnh minh chứng dựng từ kết quả HTTP và truy vấn thực tế](week-06-demo.png).
