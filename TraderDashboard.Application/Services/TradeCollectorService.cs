using Microsoft.Extensions.Logging;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Services;

public sealed class TradeCollectorService : ITradeCollectorService {

  private readonly ICollectorContext _collectorContext;
  private readonly IInstrumentRepository _instrumentRepository;
  private readonly ILogger<TradeCollectorService> _logger;

  public TradeCollectorService(
    ICollectorContext collectorContext,
    IInstrumentRepository instrumentRepository,
    ILogger<TradeCollectorService> logger
  ) {
    ArgumentNullException.ThrowIfNull(collectorContext);
    ArgumentNullException.ThrowIfNull(instrumentRepository);
    ArgumentNullException.ThrowIfNull(logger);

    _collectorContext = collectorContext;
    _instrumentRepository = instrumentRepository;
    _logger = logger;
  }

  public async ValueTask<IReadOnlyList<TradeRow>> MapAsync(
    TradeBatch batch,
    long connectionEpoch,
    CancellationToken ct
  ) {
    _logger.LogInformation(
      "Received trade batch from Coinbase: {Count} trades.",
      batch.Trades.Count);

    List<TradeRow> rows = new(batch.Trades.Count);

    foreach (var trade in batch.Trades) {
      var instrumentKey = new InstrumentKey(batch.Exchange, trade.Symbol);
      long instrumentId = await _instrumentRepository.GetIdAsync(instrumentKey, ct);

      rows.Add(new TradeRow {
        ExchangeTradeId = trade.Id.ToString(),
        InstrumentId = instrumentId,
        CollectorId = _collectorContext.CollectorId,
        ConnectionEpoch = connectionEpoch,
        ExchangeTimestamp = trade.Timestamp,
        Price = trade.Price.Value,
        Size = trade.Quantity.Value,
        Side = trade.Side,
        SequenceNumber = batch.SequenceNumber.Value
      });
    }

    return rows;
  }

}
