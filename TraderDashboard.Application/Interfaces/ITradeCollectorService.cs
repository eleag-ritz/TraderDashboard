using TraderDashboard.Application.DTOs;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 

public interface ITradeCollectorService {

  ValueTask<IReadOnlyList<TradeRow>> MapAsync(
    TradeBatch batch, long connectionEpoch, CancellationToken ct);
}