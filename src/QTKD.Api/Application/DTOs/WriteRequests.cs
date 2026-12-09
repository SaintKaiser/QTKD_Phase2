using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QTKD.Api.Domain.Enums;

namespace QTKD.Api.Application.DTOs;

public record CustomerRequest(
    [Required, StringLength(50)] string CustomerCode,
    [Required, StringLength(200)] string Name,
    [StringLength(50)] string? TaxCode,
    [StringLength(300)] string? Address,
    [StringLength(150)] string? Representative,
    [StringLength(200)] string? ContactInfo,
    [EnumDataType(typeof(CustomerStatus))]
    [property: JsonConverter(typeof(JsonStringEnumConverter<CustomerStatus>))]
    CustomerStatus Status = CustomerStatus.Active);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ContractRequest(
    [Required, StringLength(50)] string ContractNo,
    [Range(1, int.MaxValue)] int CustomerId,
    [StringLength(250)] string? Title,
    [Required] DateOnly? StartDate,
    [Required] DateOnly? EndDate,
    decimal ContractValue,
    [StringLength(500)] string? PaymentTerms,
    [StringLength(1000)] string? ServiceTerms,
    [StringLength(500)] string? AttachmentUrl);

public record PriceListRequest(
    [Required, StringLength(50)] string Code,
    [Required, StringLength(200)] string Name,
    [Range(1, int.MaxValue)] int? CustomerId,
    [Range(1, int.MaxValue)] int? ContractId,
    [StringLength(100)] string? ServiceGroup,
    [Required] DateOnly? EffectiveDate,
    DateOnly? ExpiryDate);

public record PriceItemRequest(
    [Required, StringLength(50)] string ServiceCode,
    [Required, StringLength(200)] string ServiceName,
    [Required, StringLength(50)] string Unit,
    decimal UnitPrice,
    [Required, StringLength(10)] string Currency = "VND");
