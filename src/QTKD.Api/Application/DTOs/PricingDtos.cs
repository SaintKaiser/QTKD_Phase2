namespace QTKD.Api.Application.DTOs;

public record PriceListDto(
    int Id,
    string Code,
    string Name,
    int? CustomerId,
    int? ContractId,
    string? ServiceGroup,
    DateTime EffectiveDate,
    DateTime? ExpiryDate,
    int Version,
    string Status);

public record PriceItemDto(
    int Id,
    int PriceListId,
    string ServiceCode,
    string ServiceName,
    string Unit,
    decimal UnitPrice,
    string Currency);
