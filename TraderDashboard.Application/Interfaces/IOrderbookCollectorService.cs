using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Services;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 

public interface IOrderbookCollectorService {

  ValueTask<IReadOnlyList<OrderbookRow>> MapUpdatesAsync(
    OrderBookUpdateBatch batch, IngestionOrigin origin, CancellationToken ct);

  ValueTask<IReadOnlyList<SnapshotRow>> MapSnapshotAsync(
    OrderBookUpdateBatch batch, IngestionOrigin origin, CancellationToken ct);


}
