using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 

public interface IMarketDataWal {

  Task Create(Guid connectionId);

  ValueTask AppendAsync(
    ReadOnlyMemory<byte> payload, 
    CancellationToken ct
  );

  IAsyncEnumerable<WalEntry> ReadAsync(CancellationToken ct);
}
