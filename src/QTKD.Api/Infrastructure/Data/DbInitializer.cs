using Microsoft.EntityFrameworkCore;
using QTKD.Api.Domain.Entities;
using QTKD.Api.Domain.Enums;

namespace QTKD.Api.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(QtkdDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.Customers.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var minhPhat = new Customer
        {
            CustomerCode = "KH-001",
            Name = "Công ty TNHH Minh Phát",
            TaxCode = "0312345678",
            Address = "120 Nguyễn Văn Linh, Quận 7, TP.HCM",
            Representative = "Nguyễn Văn An",
            ContactInfo = "an.nguyen@minhphat.vn | 0901234567",
            Status = CustomerStatus.Active,
            CreatedAt = now,
            UpdatedAt = now
        };

        var saigonLogistics = new Customer
        {
            CustomerCode = "KH-002",
            Name = "Công ty Cổ phần Logistics Sài Gòn",
            TaxCode = "0309876543",
            Address = "45 Lê Lợi, Quận 1, TP.HCM",
            Representative = "Trần Thị Bình",
            ContactInfo = "binh.tran@sglogistics.vn | 0909876543",
            Status = CustomerStatus.Active,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Customers.AddRange(minhPhat, saigonLogistics);
        await context.SaveChangesAsync(cancellationToken);

        var draftContract = new Contract
        {
            ContractNo = "HD-2026-018",
            CustomerId = minhPhat.Id,
            Title = "Hợp đồng dịch vụ logistics và lưu kho năm 2026",
            StartDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            ContractValue = 500_000_000m,
            PaymentTerms = "Thanh toán định kỳ hàng tháng trong vòng 15 ngày kể từ ngày xuất hóa đơn",
            ServiceTerms = "Vận chuyển, bốc xếp container và lưu kho bãi theo bảng giá hiệu lực",
            AttachmentUrl = null,
            Status = ContractStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Contracts.Add(draftContract);
        await context.SaveChangesAsync(cancellationToken);

        var priceList = new PriceList
        {
            Code = "BG-2026-001",
            Name = "Bảng giá dịch vụ cảng và lưu kho chuẩn 2026",
            CustomerId = minhPhat.Id,
            ContractId = draftContract.Id,
            ServiceGroup = "Khai thác cảng & Lưu kho",
            EffectiveDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            ExpiryDate = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            Version = 1,
            Status = PriceListStatus.Effective,
            CreatedAt = now,
            UpdatedAt = now,
            PriceItems = new List<PriceItem>
            {
                new()
                {
                    ServiceCode = "LIFT_CONT_20",
                    ServiceName = "Bốc xếp container 20ft",
                    Unit = "Container",
                    UnitPrice = 850_000m,
                    Currency = "VND"
                },
                new()
                {
                    ServiceCode = "STORAGE_DAY",
                    ServiceName = "Lưu kho bãi tiêu chuẩn",
                    Unit = "Ngày/m2",
                    UnitPrice = 45_000m,
                    Currency = "VND"
                }
            }
        };

        context.PriceLists.Add(priceList);
        await context.SaveChangesAsync(cancellationToken);
    }
}
