using QTKD.Api.Domain.Enums;

namespace QTKD.Api.Domain.Entities;

/// <summary>
/// Bảng giá dịch vụ áp dụng theo khách hàng, hợp đồng hoặc nhóm dịch vụ.
/// </summary>
public class PriceList
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public int? ContractId { get; set; }
    public string? ServiceGroup { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int Version { get; set; } = 1;
    public PriceListStatus Status { get; set; } = PriceListStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Customer? Customer { get; set; }
    public Contract? Contract { get; set; }
    public ICollection<PriceItem> PriceItems { get; set; } = new List<PriceItem>();
}
