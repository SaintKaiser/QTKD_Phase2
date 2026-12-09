namespace QTKD.Api.Domain.Entities;

/// <summary>
/// Chi tiết đơn giá dịch vụ thuộc một bảng giá.
/// </summary>
public class PriceItem
{
    public int Id { get; set; }
    public int PriceListId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "VND";

    public PriceList PriceList { get; set; } = null!;
}
