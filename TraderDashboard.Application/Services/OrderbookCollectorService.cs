using Microsoft.Extensions.Logging;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.Enums;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Services;

public readonly record struct ParsedMessage(SequenceMark Sequence, ExchangeMessage Message);

public readonly record struct IngestionOrigin(string ShardId, long ConnectionEpoch);


public sealed class OrderbookCollectorService : IOrderbookCollectorService {
  private readonly ICollectorContext _collectorContext;
  private readonly IInstrumentRepository _instrumentRepository;
  private readonly ILogger<OrderbookCollectorService> _logger;

  public OrderbookCollectorService(
    ICollectorContext collectorContext,
    IInstrumentRepository instrumentRepository, 
    ILogger<OrderbookCollectorService> logger) {

    ArgumentNullException.ThrowIfNull(collectorContext);
    ArgumentNullException.ThrowIfNull(instrumentRepository);
    ArgumentNullException.ThrowIfNull(logger);

    _collectorContext = collectorContext;
    _instrumentRepository = instrumentRepository;
    _logger = logger;
  }

  public async ValueTask<IReadOnlyList<OrderbookRow>> MapUpdatesAsync(
    OrderBookUpdateBatch batch, IngestionOrigin origin, CancellationToken ct) {
    if (batch.Updates.Count == 0) 
      return [];
    
    _logger.LogDebug("Mapping {Count} orderbook update(s).", batch.Updates.Count);

    Dictionary<Symbol, long> ids = await ResolveAsync(
      batch.Exchange, batch.Updates.Select(u => u.Symbol), ct);

    List<OrderbookRow> rows = new(batch.Updates.Count);

    foreach (OrderBookUpdate upd in batch.Updates) {
      long instrumentId = ids[upd.Symbol];

      rows.Add(upd switch {
        UpsertOrderBookUpdate upsert => new OrderbookRow {
          CollectorId = _collectorContext.CollectorId,
          InstrumentId = instrumentId,
          ConnectionEpoch = origin.ConnectionEpoch,
          ExchangeTimestamp = upd.Timestamp,
          Price = upsert.PriceLevel.Price.Value,
          Quantity = upsert.PriceLevel.Quantity.Value,
          Side = upsert.Side,
          UpdateType = UpdateType.Upsert,
          SequenceNumber = upsert.SequenceNumber.Value
        },
        RemoveOrderBookUpdate remove => new OrderbookRow {
          CollectorId = _collectorContext.CollectorId,
          InstrumentId = instrumentId,
          ConnectionEpoch = origin.ConnectionEpoch,
          ExchangeTimestamp = remove.Timestamp,
          Price = remove.Price.Value,
          Quantity = 0m,
          Side = remove.Side,
          UpdateType = UpdateType.Remove,
          SequenceNumber = remove.SequenceNumber.Value
        },
        _ => throw new NotSupportedException(
          $"Unhandled update type {upd.GetType().Name}")
      });
    }
    return rows;
  }

  private async ValueTask<IReadOnlyList<SnapshotRow>> MapSnapshotAsync(
    OrderBookUpdateBatch batch,  IngestionOrigin origin, CancellationToken ct) {
    if (batch.Snapshots.Count == 0)
      return [];

    Dictionary<Symbol, long> ids = await ResolveAsync(
      batch.Exchange, batch.Snapshots.Select(s => s.Symbol), ct);

    List<SnapshotRow> rows = new(batch.Snapshots.Count);

    foreach (OrderbookSnapshot snapshot in batch.Snapshots) {
      long instrumentId = ids[snapshot.Symbol];

      Guid id = SnapshotId.Derive(
        _collectorContext.CollectorId,
        origin.ShardId,
        origin.ConnectionEpoch,
        batch.SequenceNumber.Value,
        instrumentId);

      var levels = new Dictionary<(BookSide, decimal), 
        SnapshotLevelRow>(snapshot.Levels.Count);

      foreach (OrderbookLevel level in snapshot.Levels) {
        levels[(level.Side, level.PriceLevel.Price.Value)] = new SnapshotLevelRow(
          level.Side, level.PriceLevel.Price.Value, level.PriceLevel.Quantity.Value);
      }

      if (levels.Count != snapshot.Levels.Count)
        _logger.LogWarning(
          "Snapshot for symbol {Symbol} at seq {Sequence} contained {Dupes} duplicate level(s)",
          snapshot.Symbol, batch.SequenceNumber.Value, snapshot.Levels.Count - levels.Count);

      _logger.LogInformation("Book snapshot for {Symbol}: {Levels} level(s) " +
        "at seq {Sequence}, epoch {Epoch}.",
        snapshot.Symbol, levels.Count, batch.SequenceNumber.Value, origin.ConnectionEpoch);

      rows.Add(new SnapshotRow {
        Id = id,
        InstrumentId = instrumentId,
        CollectorId = _collectorContext.CollectorId,
        ShardId = origin.ShardId,
        ConnectionEpoch = origin.ConnectionEpoch,
        SequenceNumber = batch.SequenceNumber.Value,
        ExchangeTimestamp = batch.Timestamp,
        Levels = [.. levels.Values]
      });
    }
    return rows;
  }


  private async ValueTask<Dictionary<Symbol, long>> ResolveAsync(
    Exchange exchange, IEnumerable<Symbol> symbols, CancellationToken ct) {
    Dictionary<Symbol, long> ids = [];

    foreach (Symbol symbol in symbols) {
      if (ids.ContainsKey(symbol))
        continue;

      ids[symbol] = await _instrumentRepository.GetIdAsync(
        new(exchange, symbol), ct);
    }
    return ids;
  }

 
}
