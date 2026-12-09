using Microsoft.EntityFrameworkCore;
using QTKD.Api.Application.DTOs;
using QTKD.Api.Domain.Entities;
using QTKD.Api.Domain.Enums;
using QTKD.Api.Infrastructure.Data;

namespace QTKD.Api.Application.Services;

public interface IPricingService
{
    Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken cancellationToken);
    Task<PriceListDto> GetPriceListAsync(int id, CancellationToken cancellationToken);
    Task<PriceListDto> CreatePriceListAsync(PriceListRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<PriceItemDto>> GetItemsAsync(int priceListId, CancellationToken cancellationToken);
    Task<PriceItemDto> GetItemAsync(int priceListId, int itemId, CancellationToken cancellationToken);
    Task<PriceItemDto> AddItemAsync(int priceListId, PriceItemRequest request, CancellationToken cancellationToken);
}

public class PricingService(QtkdDbContext dbContext) : IPricingService
{
    public async Task<IReadOnlyList<PriceListDto>> GetPriceListsAsync(CancellationToken cancellationToken)
    {
        var lists = await dbContext.PriceLists.AsNoTracking().OrderBy(p => p.Id).ToListAsync(cancellationToken);
        return lists.ConvertAll(ToDto);
    }

    public async Task<PriceListDto> GetPriceListAsync(int id, CancellationToken cancellationToken)
    {
        var priceList = await dbContext.PriceLists.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw PriceListNotFound(id);
        return ToDto(priceList);
    }

    public async Task<PriceListDto> CreatePriceListAsync(PriceListRequest request, CancellationToken cancellationToken)
    {
        if (request.EffectiveDate is not { } effective || effective == DateOnly.MinValue ||
            request.ExpiryDate is { } expiry && expiry < effective)
        {
            throw new BusinessException(BusinessError.Invalid, "PRC-02",
                "Cần ngày bắt đầu hiệu lực. Ngày hết hiệu lực, nếu có, phải bằng hoặc sau ngày bắt đầu.");
        }

        if (request.CustomerId is null && request.ContractId is null && string.IsNullOrWhiteSpace(request.ServiceGroup))
        {
            throw new BusinessException(BusinessError.Invalid, "PRC-01",
                "Cần chỉ định khách hàng, hợp đồng hoặc nhóm dịch vụ áp dụng.");
        }

        if (request.CustomerId is int customerId && !await dbContext.Customers.AnyAsync(
            c => c.Id == customerId && c.Status == CustomerStatus.Active, cancellationToken))
        {
            throw new BusinessException(BusinessError.Invalid, "INVALID_CUSTOMER", "Khách hàng phải tồn tại và đang hoạt động.");
        }

        if (request.ContractId is int contractId && !await dbContext.Contracts.AnyAsync(
            c => c.Id == contractId && (request.CustomerId == null || c.CustomerId == request.CustomerId),
            cancellationToken))
        {
            throw new BusinessException(BusinessError.Invalid, "INVALID_CONTRACT",
                "Hợp đồng phải tồn tại và thuộc khách hàng được chỉ định, nếu có.");
        }

        var priceList = new PriceList
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            CustomerId = request.CustomerId,
            ContractId = request.ContractId,
            ServiceGroup = request.ServiceGroup?.Trim(),
            EffectiveDate = effective.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            ExpiryDate = request.ExpiryDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
        };
        dbContext.PriceLists.Add(priceList);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(priceList);
    }

    public async Task<IReadOnlyList<PriceItemDto>> GetItemsAsync(int priceListId, CancellationToken cancellationToken)
    {
        await EnsurePriceListExistsAsync(priceListId, cancellationToken);
        var items = await dbContext.PriceItems.AsNoTracking()
            .Where(i => i.PriceListId == priceListId).OrderBy(i => i.Id).ToListAsync(cancellationToken);
        return items.ConvertAll(ToDto);
    }

    public async Task<PriceItemDto> GetItemAsync(int priceListId, int itemId, CancellationToken cancellationToken)
    {
        var item = await dbContext.PriceItems.AsNoTracking()
            .SingleOrDefaultAsync(i => i.PriceListId == priceListId && i.Id == itemId, cancellationToken)
            ?? throw new BusinessException(BusinessError.NotFound, "PRICE_ITEM_NOT_FOUND",
                $"Không tìm thấy hạng mục {itemId} trong bảng giá {priceListId}.");
        return ToDto(item);
    }

    public async Task<PriceItemDto> AddItemAsync(int priceListId, PriceItemRequest request, CancellationToken cancellationToken)
    {
        await EnsurePriceListExistsAsync(priceListId, cancellationToken);
        if (request.UnitPrice <= 0 || request.UnitPrice > 9_999_999_999_999_999.99m ||
            decimal.Round(request.UnitPrice, 2) != request.UnitPrice)
        {
            throw new BusinessException(BusinessError.Invalid, "INVALID_UNIT_PRICE",
                "Đơn giá phải lớn hơn 0 và phù hợp định dạng tối đa 16 chữ số nguyên, 2 chữ số thập phân.");
        }

        var item = new PriceItem
        {
            PriceListId = priceListId,
            ServiceCode = request.ServiceCode.Trim(),
            ServiceName = request.ServiceName.Trim(),
            Unit = request.Unit.Trim(),
            UnitPrice = request.UnitPrice,
            Currency = request.Currency.Trim()
        };
        dbContext.PriceItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(item);
    }

    private async Task EnsurePriceListExistsAsync(int id, CancellationToken cancellationToken)
    {
        if (!await dbContext.PriceLists.AnyAsync(p => p.Id == id, cancellationToken))
        {
            throw PriceListNotFound(id);
        }
    }

    private static BusinessException PriceListNotFound(int id) =>
        new(BusinessError.NotFound, "PRICE_LIST_NOT_FOUND", $"Không tìm thấy bảng giá {id}.");

    private static PriceListDto ToDto(PriceList p) => new(p.Id, p.Code, p.Name, p.CustomerId,
        p.ContractId, p.ServiceGroup, p.EffectiveDate, p.ExpiryDate, p.Version, p.Status.ToString());

    private static PriceItemDto ToDto(PriceItem i) => new(i.Id, i.PriceListId, i.ServiceCode,
        i.ServiceName, i.Unit, i.UnitPrice, i.Currency);
}
