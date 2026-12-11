using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QTKD.Api.Application.DTOs;
using QTKD.Api.Domain.Enums;
using QTKD.Api.Infrastructure.Data;

namespace QTKD.Tests.IntegrationTests;

[Trait("Category", "Integration")]
public class ContractWorkflowIntegrationTests : IClassFixture<QtkdWebApplicationFactory>, IAsyncLifetime
{
    private readonly QtkdWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ContractWorkflowIntegrationTests(QtkdWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<T> UsingDbAsync<T>(Func<QtkdDbContext, Task<T>> action)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        return await action(db);
    }

    [Fact]
    public async Task TC01_CreateValidCustomer_ShouldReturn201AndPersistInDatabase()
    {
        var response = await _client.PostAsJsonAsync("/api/customers", new
        {
            customerCode = "KH-IT-001",
            name = "Công ty Minh Phát Integration",
            taxCode = "0312345001",
            status = "Active"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CustomerDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("KH-IT-001", created.CustomerCode);
        Assert.Equal("Active", created.Status);

        var getResponse = await _client.GetAsync($"/api/customers/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<CustomerDto>(JsonOptions);
        Assert.NotNull(fetched);
        Assert.Equal(created.Name, fetched.Name);

        var dbExists = await UsingDbAsync(db => db.Customers.AnyAsync(c => c.Id == created.Id && c.CustomerCode == "KH-IT-001"));
        Assert.True(dbExists);
    }

    [Fact]
    public async Task TC02_CreateCustomerMissingRequiredFields_ShouldReturn400WithValidationErrors()
    {
        var beforeCount = await UsingDbAsync(db => db.Customers.CountAsync());

        var response = await _client.PostAsJsonAsync("/api/customers", new
        {
            customerCode = "",
            name = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("CustomerCode", out _));
        Assert.True(errors.TryGetProperty("Name", out _));

        var afterCount = await UsingDbAsync(db => db.Customers.CountAsync());
        Assert.Equal(beforeCount, afterCount);
    }

    [Fact]
    public async Task TC03_UpdateContractInDraft_ShouldReturn200AndPersistChanges()
    {
        var createResp = await _client.PostAsJsonAsync("/api/contracts", new
        {
            contractNo = "HD-IT-003",
            customerId = 1,
            title = "Bản nháp ban đầu",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 50000000
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(created);

        var updateResp = await _client.PutAsJsonAsync($"/api/contracts/{created.Id}", new
        {
            contractNo = "HD-IT-003",
            customerId = 1,
            title = "Bản nháp đã sửa",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 75000000,
            serviceTerms = "Vận chuyển và lưu kho container"
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await updateResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal("Bản nháp đã sửa", updated.Title);
        Assert.Equal(75000000m, updated.ContractValue);
        Assert.Equal("Draft", updated.Status);

        var dbContract = await UsingDbAsync(db => db.Contracts.AsNoTracking().SingleAsync(c => c.Id == created.Id));
        Assert.Equal("Bản nháp đã sửa", dbContract.Title);
        Assert.Equal(75000000m, dbContract.ContractValue);
    }

    [Fact]
    public async Task TC04_UpdateContractInPendingApproval_ShouldReturn409AndKeepDataUnchanged()
    {
        var createResp = await _client.PostAsJsonAsync("/api/contracts", new
        {
            contractNo = "HD-IT-004",
            customerId = 1,
            title = "Hợp đồng đã trình duyệt",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 60000000,
            serviceTerms = "Điều khoản đầy đủ"
        });
        var created = await createResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(created);

        var submitResp = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        var updateResp = await _client.PutAsJsonAsync($"/api/contracts/{created.Id}", new
        {
            contractNo = "HD-IT-004",
            customerId = 1,
            title = "Cố tình sửa sau khi gửi",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 99999999,
            serviceTerms = "Thay đổi trái phép"
        });

        Assert.Equal(HttpStatusCode.Conflict, updateResp.StatusCode);
        var body = await updateResp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("CTR-01", doc.RootElement.GetProperty("code").GetString());

        var dbContract = await UsingDbAsync(db => db.Contracts.AsNoTracking().SingleAsync(c => c.Id == created.Id));
        Assert.Equal("Hợp đồng đã trình duyệt", dbContract.Title);
        Assert.Equal(60000000m, dbContract.ContractValue);
        Assert.Equal(ContractStatus.PendingApproval, dbContract.Status);
    }

    [Fact]
    public async Task TC05_SubmitContractMissingCtr02Condition_ShouldReturn400AndRemainDraft()
    {
        var createResp = await _client.PostAsJsonAsync("/api/contracts", new
        {
            contractNo = "HD-IT-005",
            customerId = 1,
            title = "Hợp đồng thiếu nội dung",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 40000000
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(created);

        var submitResp = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, submitResp.StatusCode);

        var body = await submitResp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("CTR-02", doc.RootElement.GetProperty("code").GetString());

        var getResp = await _client.GetFromJsonAsync<ContractDetailDto>($"/api/contracts/{created.Id}", JsonOptions);
        Assert.NotNull(getResp);
        Assert.Equal("Draft", getResp.Status);

        var dbStatus = await UsingDbAsync(db => db.Contracts.Where(c => c.Id == created.Id).Select(c => c.Status).SingleAsync());
        Assert.Equal(ContractStatus.Draft, dbStatus);
    }

    [Fact]
    public async Task TC06_SubmitValidContract_ShouldTransitionToPendingApproval()
    {
        var createResp = await _client.PostAsJsonAsync("/api/contracts", new
        {
            contractNo = "HD-IT-006",
            customerId = 1,
            title = "Hợp đồng hợp lệ",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 80000000,
            serviceTerms = "Dịch vụ khai thác cảng"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(created);

        var submitResp = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

        var submitted = await submitResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(submitted);
        Assert.Equal("PendingApproval", submitted.Status);

        var getResp = await _client.GetFromJsonAsync<ContractDetailDto>($"/api/contracts/{created.Id}", JsonOptions);
        Assert.NotNull(getResp);
        Assert.Equal("PendingApproval", getResp.Status);

        var dbStatus = await UsingDbAsync(db => db.Contracts.Where(c => c.Id == created.Id).Select(c => c.Status).SingleAsync());
        Assert.Equal(ContractStatus.PendingApproval, dbStatus);
    }

    [Fact]
    public async Task TC07_AttemptDirectDraftToApproved_ShouldReturn400AndRemainDraft()
    {
        var createResp = await _client.PostAsJsonAsync("/api/contracts", new
        {
            contractNo = "HD-IT-007",
            customerId = 1,
            title = "Hợp đồng thử nhảy trạng thái",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 50000000,
            serviceTerms = "Điều khoản"
        });
        var created = await createResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(created);

        using var content = new StringContent("""
        {
          "contractNo": "HD-IT-007",
          "customerId": 1,
          "title": "Hợp đồng thử nhảy trạng thái",
          "startDate": "2026-12-01",
          "endDate": "2027-12-31",
          "contractValue": 50000000,
          "serviceTerms": "Điều khoản",
          "status": "Approved"
        }
        """, Encoding.UTF8, "application/json");

        var putResp = await _client.PutAsync($"/api/contracts/{created.Id}", content);
        Assert.Equal(HttpStatusCode.BadRequest, putResp.StatusCode);

        var dbStatus = await UsingDbAsync(db => db.Contracts.Where(c => c.Id == created.Id).Select(c => c.Status).SingleAsync());
        Assert.Equal(ContractStatus.Draft, dbStatus);
    }

    [Fact]
    public async Task TC08_DuplicateSubmitSameContract_ShouldReturn409WithoutDuplicateChange()
    {
        var createResp = await _client.PostAsJsonAsync("/api/contracts", new
        {
            contractNo = "HD-IT-008",
            customerId = 1,
            title = "Hợp đồng test gửi lặp",
            startDate = "2026-12-01",
            endDate = "2027-12-31",
            contractValue = 90000000,
            serviceTerms = "Điều khoản chuẩn"
        });
        var created = await createResp.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(created);

        var firstSubmit = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, firstSubmit.StatusCode);
        var firstDto = await firstSubmit.Content.ReadFromJsonAsync<ContractDetailDto>(JsonOptions);
        Assert.NotNull(firstDto);

        var secondSubmit = await _client.PostAsync($"/api/contracts/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, secondSubmit.StatusCode);

        var body = await secondSubmit.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("INVALID_SUBMIT_STATUS", doc.RootElement.GetProperty("code").GetString());

        var dbContract = await UsingDbAsync(db => db.Contracts.AsNoTracking().SingleAsync(c => c.Id == created.Id));
        Assert.Equal(ContractStatus.PendingApproval, dbContract.Status);
        Assert.Equal(firstDto.UpdatedAt, dbContract.UpdatedAt);
    }
}
