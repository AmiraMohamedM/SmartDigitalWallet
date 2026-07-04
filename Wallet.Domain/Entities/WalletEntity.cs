using Wallet.Domain.Common;
using Wallet.Domain.Enums;

namespace Wallet.Domain.Entities;

public class WalletEntity : BaseEntity
{
    public Guid UserId { get; set; }
    public decimal Balance { get; set; } = 0m;
    public string Currency { get; set; } = "EGP";
    public WalletStatus Status { get; set; } = WalletStatus.Active;

    // Optimistic concurrency token — EF Core uses this to detect
    // concurrent updates (e.g. two simultaneous transfers from the same wallet).
    // Mapped as SQL Server rowversion in the Infrastructure configuration.
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<WalletTransaction> SentTransactions { get; set; } = new List<WalletTransaction>();
    public ICollection<WalletTransaction> ReceivedTransactions { get; set; } = new List<WalletTransaction>();
}
