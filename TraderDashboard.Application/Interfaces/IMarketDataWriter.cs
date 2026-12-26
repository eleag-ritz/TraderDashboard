using TraderDashboard.Application.DTOs;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 

public interface IMarketDataWriter {
  Task WriteAsync(
    IReadOnlyList<TradeRow> trades,
    IReadOnlyList<OrderbookRow> levels,
    IReadOnlyList<SnapshotRow> snapshots,
    IReadOnlyCollection<SequenceGap> gaps,
    CancellationToken ct);

  Task TruncateForwardAsync(string shardId, Checkpoint checpoint, CancellationToken ct);
}
