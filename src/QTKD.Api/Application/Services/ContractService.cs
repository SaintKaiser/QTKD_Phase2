using Microsoft.EntityFrameworkCore;
using QTKD.Api.Application.DTOs;
using QTKD.Api.Domain.Entities;
using QTKD.Api.Domain.Enums;
using QTKD.Api.Infrastructure.Data;

namespace QTKD.Api.Application.Services;

public interface IContractService
{
    Task<ContractDetailDto?> GetContractByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ContractDetailDto> CreateAsync(ContractRequest request, CancellationToken cancellationToken);
    Task<ContractDetailDto> UpdateAsync(int id, ContractRequest request, CancellationToken cancellationToken);
    Task<ContractDetailDto> SubmitAsync(int id, CancellationToken cancellationToken);
}

public class ContractService : IContractService
{
    private readonly QtkdDbContext _dbContext;

    public ContractService(QtkdDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ContractDetailDto?> GetContractByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var contract = await _dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Customer)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        return contract is null ? null : ToDto(contract);
    }

    public async Task<ContractDetailDto> CreateAsync(ContractRequest request, CancellationToken cancellationToken)
    {
        var contract = new Contract();
        await ApplyAsync(contract, request, cancellationToken);
        contract.CreatedAt = contract.UpdatedAt;
        _dbContext.Contracts.Add(contract);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(contract);
    }

    public async Task<ContractDetailDto> UpdateAsync(int id, ContractRequest request, CancellationToken cancellationToken)
    {
        var contract = await FindAsync(id, cancellationToken);
        if (contract.Status is not (ContractStatus.Draft or ContractStatus.RevisionRequested))
        {
            throw new BusinessException(BusinessError.Conflict, "CTR-01",
                $"Chỉ được sửa hợp đồng ở Draft hoặc RevisionRequested. Trạng thái hiện tại: {contract.Status}.");
        }

        await ApplyAsync(contract, request, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(contract);
    }

    public async Task<ContractDetailDto> SubmitAsync(int id, CancellationToken cancellationToken)
    {
        var contract = await FindAsync(id, cancellationToken);
        if (contract.Status != ContractStatus.Draft)
        {
            throw new BusinessException(BusinessError.Conflict, "INVALID_SUBMIT_STATUS",
                $"Chỉ được gửi hợp đồng ở Draft. Trạng thái hiện tại: {contract.Status}.");
        }

        if (contract.Customer.Status != CustomerStatus.Active)
        {
            throw new BusinessException(BusinessError.Invalid, "CTR-02", "Khách hàng phải đang hoạt động.");
        }

        if (contract.StartDate == default || contract.EndDate.Date < contract.StartDate.Date)
        {
            throw new BusinessException(BusinessError.Invalid, "CTR-02", "Khoảng ngày hiệu lực không hợp lệ.");
        }

        var hasAttachment = Uri.TryCreate(contract.AttachmentUrl, UriKind.Absolute, out var attachment)
            && attachment.Scheme is "http" or "https" && attachment.Host.Length > 0;
        if (string.IsNullOrWhiteSpace(contract.ServiceTerms) && !hasAttachment)
        {
            throw new BusinessException(BusinessError.Invalid, "CTR-02",
                "Cần có điều khoản dịch vụ hoặc đường dẫn HTTP(S) hợp lệ đến tệp đính kèm.");
        }

        contract.Status = ContractStatus.PendingApproval;
        contract.UpdatedAt = NextUpdatedAt(contract.UpdatedAt);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(contract);
    }

    private async Task<Contract> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.Contracts.Include(c => c.Customer)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new BusinessException(BusinessError.NotFound, "CONTRACT_NOT_FOUND", $"Không tìm thấy hợp đồng {id}.");
    }

    private async Task ApplyAsync(Contract contract, ContractRequest request, CancellationToken cancellationToken)
    {
        if (request.StartDate is not { } start || request.EndDate is not { } end ||
            start == DateOnly.MinValue || end < start)
        {
            throw new BusinessException(BusinessError.Invalid, "INVALID_CONTRACT_DATES",
                "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu hiệu lực.");
        }

        if (request.ContractValue < 0 || request.ContractValue > 9_999_999_999_999_999.99m ||
            decimal.Round(request.ContractValue, 2) != request.ContractValue)
        {
            throw new BusinessException(BusinessError.Invalid, "INVALID_CONTRACT_VALUE",
                "Giá trị hợp đồng phải không âm và phù hợp định dạng tối đa 16 chữ số nguyên, 2 chữ số thập phân.");
        }

        var customer = await _dbContext.Customers.SingleOrDefaultAsync(
            c => c.Id == request.CustomerId && c.Status == CustomerStatus.Active, cancellationToken)
            ?? throw new BusinessException(BusinessError.Invalid, "INVALID_CUSTOMER", "Khách hàng phải tồn tại và đang hoạt động.");

        contract.ContractNo = request.ContractNo.Trim();
        contract.CustomerId = customer.Id;
        contract.Customer = customer;
        contract.Title = request.Title?.Trim();
        contract.StartDate = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        contract.EndDate = end.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        contract.ContractValue = request.ContractValue;
        contract.PaymentTerms = request.PaymentTerms?.Trim();
        contract.ServiceTerms = request.ServiceTerms?.Trim();
        contract.AttachmentUrl = request.AttachmentUrl?.Trim();
        contract.UpdatedAt = NextUpdatedAt(contract.UpdatedAt);
    }

    private static DateTime NextUpdatedAt(DateTime previous)
    {
        // PostgreSQL stores timestamps at microsecond precision.
        const long ticksPerMicrosecond = TimeSpan.TicksPerMicrosecond;
        var now = DateTime.UtcNow.Ticks / ticksPerMicrosecond;
        var next = Math.Max(now, previous.Ticks / ticksPerMicrosecond + 1);
        return new DateTime(next * ticksPerMicrosecond, DateTimeKind.Utc);
    }

    private static ContractDetailDto ToDto(Contract c) => new(c.Id, c.ContractNo, c.CustomerId,
        c.Customer.CustomerCode, c.Customer.Name, c.Title, c.StartDate, c.EndDate, c.ContractValue,
        c.PaymentTerms, c.ServiceTerms, c.AttachmentUrl, c.Status.ToString(), c.CreatedAt, c.UpdatedAt);
}
