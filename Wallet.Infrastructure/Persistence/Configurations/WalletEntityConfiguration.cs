using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.Domain.Entities;

namespace Wallet.Infrastructure.Persistence.Configurations;

public class WalletEntityConfiguration : IEntityTypeConfiguration<WalletEntity>
{
    public void Configure(EntityTypeBuilder<WalletEntity> builder)
    {
        builder.ToTable("Wallets");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.Balance)
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0m);

        builder.Property(w => w.Currency)
            .HasMaxLength(3)
            .HasDefaultValue("EGP");

        // Every user has exactly one wallet in this version of the system.
        builder.HasIndex(w => w.UserId).IsUnique();

        // SQL Server rowversion column — auto-updated on every row change.
        // EF Core uses this as the concurrency token: if two requests read
        // the same wallet and try to save, the second save fails with
        // DbUpdateConcurrencyException instead of silently overwriting data.
        builder.Property(w => w.RowVersion)
            .IsRowVersion();
    }
}
