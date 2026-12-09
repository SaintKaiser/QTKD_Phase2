namespace QTKD.Api.Application.DTOs;

public record CustomerDto(
    int Id,
    string CustomerCode,
    string Name,
    string? TaxCode,
    string? Address,
    string? Representative,
    string? ContactInfo,
    string Status,
    DateTime CreatedAt);
