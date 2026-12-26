using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 

public interface IOrderBookUpdateCollectorService {
  Task HandleOrderBookUpdateBatchAsync(TradeBatch batch, CancellationToken ct);
}
