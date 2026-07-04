using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Domain.Entities;

namespace Wallet.Infrastructure.Persistence.Configurations;

public class RechargeRequestConfiguration : IEntityTypeConfiguration<RechargeRequest>
{
    public void Configure(EntityTypeBuilder<RechargeRequest> builder)
    {
        builder.ToTable("RechargeRequests");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Amount).HasColumnType("decimal(18,2)");
        builder.Property(r => r.PaymentMethod).HasMaxLength(30);

        builder.Property(r => r.IdempotencyKey).HasMaxLength(100);
        builder.HasIndex(r => r.IdempotencyKey)
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");

        builder.HasOne(r => r.Wallet)
            .WithMany()
            .HasForeignKey(r => r.WalletId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
