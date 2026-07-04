using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Wallet.Domain.Entities;

namespace Wallet.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<WalletEntity> Wallets { get; }
    DbSet<WalletTransaction> WalletTransactions { get; }
    DbSet<RechargeRequest> RechargeRequests { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
