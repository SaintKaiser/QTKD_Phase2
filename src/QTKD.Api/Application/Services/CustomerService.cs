using Microsoft.EntityFrameworkCore;
using QTKD.Api.Application.DTOs;
using QTKD.Api.Domain.Entities;
using QTKD.Api.Infrastructure.Data;

namespace QTKD.Api.Application.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default);
    Task<CustomerDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<CustomerDto> CreateAsync(CustomerRequest request, CancellationToken cancellationToken);
    Task<CustomerDto> UpdateAsync(int id, CustomerRequest request, CancellationToken cancellationToken);
}

public class CustomerService : ICustomerService
{
    private readonly QtkdDbContext _dbContext;

    public CustomerService(QtkdDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default)
    {
        var customers = await _dbContext.Customers
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .ToListAsync(cancellationToken);
        return customers.ConvertAll(ToDto);
    }

    public async Task<CustomerDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        return customer is null ? null : ToDto(customer);
    }

    public async Task<CustomerDto> CreateAsync(CustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = new Customer();
        Apply(customer, request);
        customer.CreatedAt = customer.UpdatedAt;
        _dbContext.Customers.Add(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(customer);
    }

    public async Task<CustomerDto> UpdateAsync(int id, CustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers.SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new BusinessException(BusinessError.NotFound, "CUSTOMER_NOT_FOUND", $"Không tìm thấy khách hàng {id}.");
        Apply(customer, request);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ToDto(customer);
    }

    private static void Apply(Customer customer, CustomerRequest request)
    {
        customer.CustomerCode = request.CustomerCode.Trim();
        customer.Name = request.Name.Trim();
        customer.TaxCode = request.TaxCode?.Trim();
        customer.Address = request.Address?.Trim();
        customer.Representative = request.Representative?.Trim();
        customer.ContactInfo = request.ContactInfo?.Trim();
        customer.Status = request.Status;
        var ticks = DateTime.UtcNow.Ticks;
        customer.UpdatedAt = new DateTime(ticks - ticks % TimeSpan.TicksPerMicrosecond, DateTimeKind.Utc);
    }

    private static CustomerDto ToDto(Customer c) => new(c.Id, c.CustomerCode, c.Name, c.TaxCode, c.Address,
        c.Representative, c.ContactInfo, c.Status.ToString(), c.CreatedAt);
}
