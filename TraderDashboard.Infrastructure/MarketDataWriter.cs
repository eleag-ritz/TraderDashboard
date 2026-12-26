using Microsoft.Extensions.Logging;
using Npgsql;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Configuration;

namespace TraderDashboard.Infrastructure; 

public sealed class MarketDataWriter : IMarketDataWriter {
  private readonly IDbConnectionFactory _dbConnectionFactory;
  private readonly ITradeRepository _tradeRepository;
  private readonly IOrderBookRepository _orderBookRepository;
  private readonly ISequenceGapRepository _gapsRepository;
  private readonly ILogger<MarketDataWriter> _logger;

  public MarketDataWriter(
    IDbConnectionFactory dbConnectionFactory, 
    ITradeRepository tradeRepository, 
    IOrderBookRepository orderBookRepository, 
    ISequenceGapRepository gapsRepository, 
    ILogger<MarketDataWriter> logger) {

    ArgumentNullException.ThrowIfNull(dbConnectionFactory);
    ArgumentNullException.ThrowIfNull(tradeRepository);
    ArgumentNullException.ThrowIfNull(orderBookRepository);
    ArgumentNullException.ThrowIfNull(gapsRepository);
    ArgumentNullException.ThrowIfNull(logger);
    
    _dbConnectionFactory = dbConnectionFactory;
    _tradeRepository = tradeRepository;
    _orderBookRepository = orderBookRepository;
    _gapsRepository = gapsRepository;
    _logger = logger;
  }

  public async Task WriteAsync(
    IReadOnlyList<TradeRow> trades,
    IReadOnlyList<OrderbookRow> updates,
    IReadOnlyCollection<SequenceGap> gaps,
    CancellationToken ct) {
    if (trades.Count == 0 && updates.Count == 0 && gaps.Count == 0) return;

    await using NpgsqlConnection connection = await _dbConnectionFactory.CreateAsync(ct);
    await using NpgsqlTransaction tx = await connection.BeginTransactionAsync(ct);

    try {
      await _gapsRepository.CopyBatchAsync(connection, tx, gaps, ct);

      await _tradeRepository.CopyBatchAsync(connection, tx, trades, ct);

      await _orderBookRepository.CopyBatchAsync(connection, tx, updates, ct);

      await tx.CommitAsync(ct);
    }
    catch (Exception ex) {
      await tx.RollbackAsync(CancellationToken.None);

      _logger.LogError(ex,
        "Batch writer failed: {Trades} trade(s), {Levels} level(s), {Gaps} gap(s).",
        trades.Count, updates.Count, gaps.Count);

      throw;
    }
  }

  public async Task TruncateForwardAsync(
    string shardId, Checkpoint checkpoint, CancellationToken ct) {

  }
}
