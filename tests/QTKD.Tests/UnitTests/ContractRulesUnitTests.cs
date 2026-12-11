using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Application.DTOs;
using QTKD.Api.Application.Services;
using QTKD.Api.Domain.Entities;
using QTKD.Api.Domain.Enums;
using QTKD.Api.Infrastructure.Data;

namespace QTKD.Tests.UnitTests;

[Trait("Category", "Unit")]
public class ContractRulesUnitTests
{
    private static QtkdDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<QtkdDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new QtkdDbContext(options);
    }

    private static async Task<(Customer customer, Contract contract)> SeedCustomerAndContractAsync(
        QtkdDbContext db,
        CustomerStatus customerStatus = CustomerStatus.Active,
        ContractStatus contractStatus = ContractStatus.Draft,
        string? serviceTerms = "Vận chuyển container",
        string? attachmentUrl = null)
    {
        var customer = new Customer
        {
            CustomerCode = "KH-UNIT-01",
            Name = "Công ty Minh Phát Unit",
            Status = customerStatus
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var contract = new Contract
        {
            ContractNo = "HD-UNIT-01",
            CustomerId = customer.Id,
            Title = "Hợp đồng Unit Test",
            StartDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2027, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            ContractValue = 100_000_000m,
            ServiceTerms = serviceTerms,
            AttachmentUrl = attachmentUrl,
            Status = contractStatus
        };
        db.Contracts.Add(contract);
        await db.SaveChangesAsync();

        return (customer, contract);
    }

    [Fact]
    public async Task Ctr01_UpdateContractInDraft_ShouldSucceed()
    {
        await using var db = CreateInMemoryContext();
        var (customer, contract) = await SeedCustomerAndContractAsync(db, contractStatus: ContractStatus.Draft);
        var service = new ContractService(db);

        var request = new ContractRequest(
            "HD-UNIT-01",
            customer.Id,
            "Hợp đồng đã cập nhật",
            new DateOnly(2026, 12, 1),
            new DateOnly(2027, 12, 31),
            150_000_000m,
            "Thanh toán 15 ngày",
            "Lưu kho và bốc xếp",
            null);

        var updated = await service.UpdateAsync(contract.Id, request, CancellationToken.None);

        Assert.Equal("Draft", updated.Status);
        Assert.Equal("Hợp đồng đã cập nhật", updated.Title);
        Assert.Equal(150_000_000m, updated.ContractValue);
    }

    [Fact]
    public async Task Ctr01_UpdateContractInRevisionRequested_ShouldSucceed()
    {
        await using var db = CreateInMemoryContext();
        var (customer, contract) = await SeedCustomerAndContractAsync(db, contractStatus: ContractStatus.RevisionRequested);
        var service = new ContractService(db);

        var request = new ContractRequest(
            "HD-UNIT-01",
            customer.Id,
            "Hợp đồng chỉnh sửa theo yêu cầu",
            new DateOnly(2026, 12, 1),
            new DateOnly(2027, 12, 31),
            120_000_000m,
            null,
            "Bổ sung điều khoản",
            null);

        var updated = await service.UpdateAsync(contract.Id, request, CancellationToken.None);

        Assert.Equal("RevisionRequested", updated.Status);
        Assert.Equal("Hợp đồng chỉnh sửa theo yêu cầu", updated.Title);
    }

    [Fact]
    public async Task Ctr01_UpdateContractInPendingApproval_ShouldThrowConflictAndKeepOriginalData()
    {
        await using var db = CreateInMemoryContext();
        var (customer, contract) = await SeedCustomerAndContractAsync(db, contractStatus: ContractStatus.PendingApproval);
        var service = new ContractService(db);

        var request = new ContractRequest(
            "HD-UNIT-01",
            customer.Id,
            "Cố tình sửa",
            new DateOnly(2026, 12, 1),
            new DateOnly(2027, 12, 31),
            999_000_000m,
            null,
            "Sửa trái phép",
            null);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            service.UpdateAsync(contract.Id, request, CancellationToken.None));

        Assert.Equal(BusinessError.Conflict, ex.Error);
        Assert.Equal("CTR-01", ex.Code);

        var stored = await db.Contracts.AsNoTracking().SingleAsync(c => c.Id == contract.Id);
        Assert.Equal("Hợp đồng Unit Test", stored.Title);
        Assert.Equal(100_000_000m, stored.ContractValue);
    }

    [Fact]
    public async Task Ctr02_SubmitValidContractWithServiceTerms_ShouldMoveToPendingApproval()
    {
        await using var db = CreateInMemoryContext();
        var (_, contract) = await SeedCustomerAndContractAsync(db, serviceTerms: "Dịch vụ vận chuyển");
        var service = new ContractService(db);

        var result = await service.SubmitAsync(contract.Id, CancellationToken.None);

        Assert.Equal("PendingApproval", result.Status);
    }

    [Fact]
    public async Task Ctr02_SubmitValidContractWithAttachmentUrl_ShouldMoveToPendingApproval()
    {
        await using var db = CreateInMemoryContext();
        var (_, contract) = await SeedCustomerAndContractAsync(
            db,
            serviceTerms: null,
            attachmentUrl: "https://storage.example.com/contracts/hd-unit-01.pdf");
        var service = new ContractService(db);

        var result = await service.SubmitAsync(contract.Id, CancellationToken.None);

        Assert.Equal("PendingApproval", result.Status);
    }

    [Fact]
    public async Task Ctr02_SubmitWithoutServiceTermsOrAttachment_ShouldThrowInvalidAndStayDraft()
    {
        await using var db = CreateInMemoryContext();
        var (_, contract) = await SeedCustomerAndContractAsync(db, serviceTerms: null, attachmentUrl: null);
        var service = new ContractService(db);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            service.SubmitAsync(contract.Id, CancellationToken.None));

        Assert.Equal(BusinessError.Invalid, ex.Error);
        Assert.Equal("CTR-02", ex.Code);

        var stored = await db.Contracts.AsNoTracking().SingleAsync(c => c.Id == contract.Id);
        Assert.Equal(ContractStatus.Draft, stored.Status);
    }

    [Fact]
    public async Task Ctr02_SubmitWithSuspendedCustomer_ShouldThrowInvalidAndStayDraft()
    {
        await using var db = CreateInMemoryContext();
        var (_, contract) = await SeedCustomerAndContractAsync(db, customerStatus: CustomerStatus.Suspended);
        var service = new ContractService(db);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            service.SubmitAsync(contract.Id, CancellationToken.None));

        Assert.Equal(BusinessError.Invalid, ex.Error);
        Assert.Equal("CTR-02", ex.Code);

        var stored = await db.Contracts.AsNoTracking().SingleAsync(c => c.Id == contract.Id);
        Assert.Equal(ContractStatus.Draft, stored.Status);
    }

    [Fact]
    public async Task Ctr03_CreateAndSubmit_NeverTransitionsDirectlyToApproved()
    {
        await using var db = CreateInMemoryContext();
        var (customer, _) = await SeedCustomerAndContractAsync(db);
        var service = new ContractService(db);

        var created = await service.CreateAsync(new ContractRequest(
            "HD-UNIT-02",
            customer.Id,
            "Hợp đồng mới",
            new DateOnly(2026, 12, 1),
            new DateOnly(2027, 12, 31),
            50_000_000m,
            null,
            "Điều khoản dịch vụ",
            null), CancellationToken.None);

        Assert.Equal("Draft", created.Status);

        var submitted = await service.SubmitAsync(created.Id, CancellationToken.None);
        Assert.Equal("PendingApproval", submitted.Status);
        Assert.NotEqual("Approved", submitted.Status);
    }

    [Fact]
    public void Ctr03_DeserializeContractRequestWithStatusField_ShouldBeRejected()
    {
        const string jsonWithStatus = """
        {
          "contractNo": "HD-UNIT-03",
          "customerId": 1,
          "startDate": "2026-12-01",
          "endDate": "2027-12-31",
          "contractValue": 50000000,
          "status": "Approved"
        }
        """;

        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<ContractRequest>(jsonWithStatus, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Fact]
    public async Task DoubleSubmit_SecondSubmitOnPendingApproval_ShouldThrowConflict()
    {
        await using var db = CreateInMemoryContext();
        var (_, contract) = await SeedCustomerAndContractAsync(db);
        var service = new ContractService(db);

        await service.SubmitAsync(contract.Id, CancellationToken.None);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            service.SubmitAsync(contract.Id, CancellationToken.None));

        Assert.Equal(BusinessError.Conflict, ex.Error);
        Assert.Equal("INVALID_SUBMIT_STATUS", ex.Code);
    }
}
