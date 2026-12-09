using Microsoft.EntityFrameworkCore;
using QTKD.Api.Domain.Entities;

namespace QTKD.Api.Infrastructure.Data;

public class QtkdDbContext : DbContext
{
    public QtkdDbContext(DbContextOptions<QtkdDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PriceItem> PriceItems => Set<PriceItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CustomerCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.TaxCode).HasMaxLength(50);
            entity.Property(e => e.Address).HasMaxLength(300);
            entity.Property(e => e.Representative).HasMaxLength(150);
            entity.Property(e => e.ContactInfo).HasMaxLength(200);
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();
            entity.HasIndex(e => e.CustomerCode).IsUnique();
        });

        modelBuilder.Entity<Contract>(entity =>
        {
            entity.ToTable("contracts");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ContractNo).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(250);
            entity.Property(e => e.ContractValue).HasPrecision(18, 2);
            entity.Property(e => e.PaymentTerms).HasMaxLength(500);
            entity.Property(e => e.ServiceTerms).HasMaxLength(1000);
            entity.Property(e => e.AttachmentUrl).HasMaxLength(500);
            entity.Property(e => e.UpdatedAt).IsConcurrencyToken();
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired()
                .IsConcurrencyToken();
            entity.HasIndex(e => e.ContractNo).IsUnique();

            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Contracts)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PriceList>(entity =>
        {
            entity.ToTable("price_lists");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.ServiceGroup).HasMaxLength(100);
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();
            entity.HasIndex(e => e.Code).IsUnique();

            entity.HasOne(e => e.Customer)
                .WithMany(c => c.PriceLists)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Contract)
                .WithMany(c => c.PriceLists)
                .HasForeignKey(e => e.ContractId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PriceItem>(entity =>
        {
            entity.ToTable("price_items");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ServiceCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ServiceName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Unit).HasMaxLength(50).IsRequired();
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasMaxLength(10).IsRequired();
            entity.HasIndex(e => new { e.PriceListId, e.ServiceCode }).IsUnique();

            entity.HasOne(e => e.PriceList)
                .WithMany(pl => pl.PriceItems)
                .HasForeignKey(e => e.PriceListId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
