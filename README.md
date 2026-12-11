# Hệ thống Quản trị Kinh doanh (QTKD) — Phase 2

Dự án thực hành xây dựng hệ thống Quản trị Kinh doanh (QTKD) cho Công ty ABC (dịch vụ logistics, khai thác cảng, vận chuyển, lưu kho) sử dụng **C# · ASP.NET Core Web API (.NET 10) · Entity Framework Core · PostgreSQL · xUnit**.

## Cấu trúc thư mục

```text
├── QTKD.slnx                      # Solution chính
├── src/
│   └── QTKD.Api/                  # ASP.NET Core Web API
│       ├── Controllers/           # Tầng API (HTTP endpoints)
│       ├── Application/           # Tầng xử lý nghiệp vụ (Services, DTOs)
│       ├── Domain/                # Thực thể nghiệp vụ & Enum trạng thái
│       └── Infrastructure/        # Truy cập dữ liệu (QtkdDbContext, Migrations, DbInitializer)
├── tests/                         # Dự án kiểm thử xUnit (Tuần 07)
├── docs/                          # Tài liệu thiết kế, sơ đồ kiến trúc, minh chứng
└── README.md
```

---

## Yêu cầu môi trường

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) (phiên bản 15+)
- Công cụ EF Core CLI (`dotnet-ef`):
  ```bash
  dotnet tool install --global dotnet-ef
  ```

---

## 1. Cấu hình cơ sở dữ liệu PostgreSQL

> **Lưu ý bảo mật:** Không commit mật khẩu database vào `appsettings.json` hoặc Git. File `appsettings.Development.json` đã được thêm vào `.gitignore`.

### Cách 1: Dùng `dotnet user-secrets` (Khuyến nghị cho máy cá nhân)

```bash
dotnet user-secrets init --project src/QTKD.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=<MAT_KHAU_CUA_BAN>" --project src/QTKD.Api
```

### Cách 2: Dùng biến môi trường (PowerShell)

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=<MAT_KHAU_CUA_BAN>"
```

### Cách 3: Tạo file `src/QTKD.Api/appsettings.Development.json` (không commit)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=qtkd_db;Username=postgres;Password=<MAT_KHAU_CUA_BAN>"
  }
}
```

---

## 2. Chạy Migration tạo bảng trong PostgreSQL

Khi mới clone repository về, cần `restore` và `build` trước để `dotnet-ef` đọc được metadata của project, sau đó mới chạy migration tại thư mục gốc:

```bash
dotnet restore
dotnet build
dotnet ef database update --project src/QTKD.Api --startup-project src/QTKD.Api
```

Sau khi chạy xong, database `qtkd_db` sẽ có 4 bảng chính:
- `customers`
- `contracts` (khóa ngoại `CustomerId` → `customers.Id`)
- `price_lists` (khóa ngoại tùy chọn `CustomerId`, `ContractId`)
- `price_items` (khóa ngoại `PriceListId` → `price_lists.Id`)

---

## 3. Khởi động API và Seed dữ liệu mẫu

```bash
dotnet run --project src/QTKD.Api
```

Khi ứng dụng khởi động lần đầu và kết nối thành công PostgreSQL, `DbInitializer` sẽ tự động thêm dữ liệu mẫu (nếu bảng `customers` đang trống):
- **2 Khách hàng:** `KH-001` (Công ty TNHH Minh Phát), `KH-002` (Công ty Cổ phần Logistics Sài Gòn)
- **1 Hợp đồng ở trạng thái `Draft`:** `HD-2026-018` thuộc Công ty TNHH Minh Phát
- **1 Bảng giá `BG-2026-001`** kèm **2 hạng mục `PriceItem`** (`LIFT_CONT_20`, `STORAGE_DAY`)

Truy cập Swagger UI ở môi trường Development:
- `https://localhost:<port>/swagger` hoặc `http://localhost:<port>/swagger` (xem cổng thực tế trong output của `dotnet run` hoặc `src/QTKD.Api/Properties/launchSettings.json`).

---

## 4. Kiểm thử 2 endpoint Tuần 05

### 4.1. Lấy danh sách khách hàng

```http
GET /api/customers
```

Ví dụ bằng `curl`:
```bash
curl -k https://localhost:<port>/api/customers
```

### 4.2. Lấy chi tiết hợp đồng theo Id

```http
GET /api/contracts/1
```

Ví dụ bằng `curl`:
```bash
curl -k https://localhost:<port>/api/contracts/1
```

### 4.3. Đối chiếu dữ liệu trong PostgreSQL

Kết nối vào PostgreSQL (`psql` hoặc pgAdmin) và chạy:

```sql
SELECT "Id", "CustomerCode", "Name", "Status" FROM customers;
SELECT "Id", "ContractNo", "CustomerId", "StartDate", "EndDate", "Status" FROM contracts;
SELECT pl."Id", pl."Code", pl."Name", pi."ServiceCode", pi."UnitPrice"
FROM price_lists pl
JOIN price_items pi ON pi."PriceListId" = pl."Id";
```

## 5. API và demo Tuần 06

- [Tài liệu API và đối chiếu US03, CTR-01–03](docs/week-06-api.md)
- [Request mẫu để chạy bằng HTTP Client](src/QTKD.Api/QTKD.Api.http)
- [Minh chứng chạy demo với PostgreSQL](docs/week-06-demo.png)

Chạy PostgreSQL và API theo các bước trên. Mở Swagger hoặc tệp request mẫu và lần lượt tạo khách hàng, tạo hợp đồng nháp, thử gửi khi thiếu điều khoản, bổ sung điều khoản rồi gửi lại. Thay các ID trong request bằng ID do API trả về. Tuần 06 dùng schema và migration đã có ở Tuần 05.

---

## 6. Kiểm thử tự động (Tuần 07)

Project kiểm thử xUnit nằm tại `tests/QTKD.Tests/` và sử dụng database PostgreSQL kiểm thử riêng **`qtkd_test_db`** (tự động đọc cấu hình kết nối từ `user-secrets` hoặc biến môi trường `QTKD_TEST_CONNECTION_STRING`, không chạm vào `qtkd_db`).

### Chạy toàn bộ test (Unit + Integration)

```bash
dotnet test
```

### Chạy riêng từng nhóm test

```bash
# Chỉ chạy Unit Test (CTR-01, CTR-02, CTR-03)
dotnet test --filter "Category=Unit"

# Chỉ chạy Integration Test (TC01–TC08 với PostgreSQL qtkd_test_db)
dotnet test --filter "Category=Integration"
```

### Lưu kết quả ra file TRX

```bash
dotnet test --logger "trx;LogFileName=..\..\docs\test-results.trx"
```

Xem chi tiết bảng kết quả `TC01–TC08` tại [docs/week-07-testing.md](docs/week-07-testing.md).
