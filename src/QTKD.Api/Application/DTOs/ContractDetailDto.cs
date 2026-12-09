namespace QTKD.Api.Application.DTOs;

public record ContractDetailDto(
    int Id,
    string ContractNo,
    int CustomerId,
    string CustomerCode,
    string CustomerName,
    string? Title,
    DateTime StartDate,
    DateTime EndDate,
    decimal ContractValue,
    string? PaymentTerms,
    string? ServiceTerms,
    string? AttachmentUrl,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);
