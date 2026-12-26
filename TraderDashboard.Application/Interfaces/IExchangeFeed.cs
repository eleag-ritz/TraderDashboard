using TraderDashboard.Application.Delegates;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces;


public interface IExchangeFeed {

  Task SubscribeAsync(CancellationToken ct);
  Task UnsubscribeAsync(CancellationToken ct);

  Task StartAsync(CancellationToken ct);
  Task StopAsync(CancellationToken ct);

  event MessageHandler<OrderBookUpdateBatch>? OrderBookBatchReceived;
  event MessageHandler<TradeBatch>? TradeBatchReceived;

}
