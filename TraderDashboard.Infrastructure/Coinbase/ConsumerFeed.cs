using Microsoft.Extensions.Logging;
using System.Diagnostics;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Services;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Interfaces;

namespace TraderDashboard.Infrastructure.Coinbase;

public sealed class FeedConsumerOptions {
  public int MaxBatchRows { get; init; } = 4096;
  public TimeSpan MaxBatchDelay { get; init; } = TimeSpan.FromMicroseconds(250);
}

public sealed class ConsumerFeed {
  private readonly IFrameLog _frameLog;
  private readonly IExchangeParser _coinbaseParser;

  private readonly CoinbaseSequenceValidator _sequenceValidator;
  private readonly IMessageMapper<CoinbaseTradeMessage, TradeBatch> _tradeBatchMapper;
  private readonly IMessageMapper<CoinbaseOrderBookMessage, OrderBookUpdateBatch> _updateBatchMapper;
  private readonly ITradeCollectorService _tradeCollectorService;
  private readonly IOrderbookCollectorService _bookCollectorService;
  private readonly CoinbaseFeedProducer _producer;
  private readonly FeedConsumerOptions _options;
  private readonly ICollectorContext _context;
  private readonly IMarketDataWriter _writer;
  private readonly ResnapshotBudget _resnapshotBudget;
  private readonly ILogger<ConsumerFeed> _logger;

  public ConsumerFeed(
    IFrameLog frameLog,
    IExchangeParser coinbaseParser, 
    ITradeCollectorService tradeCollectorService, 
    IOrderbookCollectorService bookCollectorService,
    CoinbaseSequenceValidator sequenceValidator,
    IMessageMapper<CoinbaseTradeMessage, TradeBatch> tradeBatchMapper,
    IMessageMapper<CoinbaseOrderBookMessage, OrderBookUpdateBatch> updateBatchMapper,
    CoinbaseFeedProducer producer, 
    FeedConsumerOptions options,
    ICollectorContext context,
    ResnapshotBudget resnapshotBudget,
    IMarketDataWriter writer,
    ILogger<ConsumerFeed> logger) {

    ArgumentNullException.ThrowIfNull(frameLog);
    ArgumentNullException.ThrowIfNull(coinbaseParser);
    ArgumentNullException.ThrowIfNull(tradeCollectorService);
    ArgumentNullException.ThrowIfNull(bookCollectorService);
    ArgumentNullException.ThrowIfNull(sequenceValidator);
    ArgumentNullException.ThrowIfNull(tradeBatchMapper);
    ArgumentNullException.ThrowIfNull(updateBatchMapper);
    ArgumentNullException.ThrowIfNull(producer);
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(logger);
    ArgumentNullException.ThrowIfNull(context);
    ArgumentNullException.ThrowIfNull(resnapshotBudget);
    ArgumentNullException.ThrowIfNull(writer);

    _frameLog = frameLog;
    _coinbaseParser = coinbaseParser;
    _tradeCollectorService = tradeCollectorService;
    _bookCollectorService = bookCollectorService;
    _sequenceValidator = sequenceValidator;
    _tradeBatchMapper = tradeBatchMapper;
    _updateBatchMapper = updateBatchMapper;
    _producer = producer;
    _options = options;
    _logger = logger;
    _context = context;
    _resnapshotBudget = resnapshotBudget;
    _writer = writer;
  }

  public async Task RunAsync(CancellationToken ct) {
    Checkpoint checkpoint = await _frameLog.ReadCheckpointAsync(ct);

    await _writer.TruncateForwardAsync(_producer.ShardId, checkpoint, ct);

    _logger.LogInformation(
      "Shard {ShardId} consumer resuming after epoch {Epoch} sequence {Seq}.",
      _producer.ShardId, checkpoint.Epoch, checkpoint.LocalSequence);

    List<TradeRow> pendingTrades = new(_options.MaxBatchRows);
    List<OrderbookRow> pendingUpdates = new(_options.MaxBatchRows);
    List<SnapshotRow> pendingSnapshots = [];
    HashSet<SequenceGap> pendingGaps = [];

    long currentEpoch = checkpoint.Epoch;
    Checkpoint highWater = checkpoint;
    long lastFlushStamp = Stopwatch.GetTimestamp();

    await foreach (LoggedFrame frame in _frameLog.ReadFrameAsync(checkpoint, ct)) {
      if (frame.Header.Epoch != currentEpoch) {
        await FlushAsync(
          pendingTrades,
          pendingUpdates,
          pendingSnapshots,
          pendingGaps,
          highWater, ct);

        lastFlushStamp = Stopwatch.GetTimestamp();
        _sequenceValidator.Reset();
        currentEpoch = frame.Header.Epoch;
      }

      ExchangeMessage message;
      try {
        message = _coinbaseParser.Parse(frame.Payload);
      }
      catch (Exception ex) {
        _logger.LogWarning(ex, "Unparsable frame at epoch {Epoch} seq {Seq}; skipping.",
          frame.Header.Epoch, frame.Header.LocalSequence);
        highWater = new Checkpoint(frame.Header.Epoch, frame.Header.LocalSequence);
        continue;
      }

      ContinuityResult continuity = _sequenceValidator.Validate(message.Sequence);

      if (continuity.InvalidatesState) {
        _logger.LogError(
          "Gap on epoch {Epoch} scope '{Scope}': expected {Expected}, saw {Observed}. "
          + "{Missing} message(s) lost.",
          frame.Header.Epoch, continuity.Scope, continuity.Expected, 
          continuity.Observed, continuity.MissingCount);

        pendingGaps.Add(new(
          CollectorId: _context.CollectorId,
          ConnectionEpoch: frame.Header.Epoch,
          Scope: continuity.Scope,
          Expected: continuity.Expected,
          Observed: continuity.Observed,
          ReceivedAtUtc: frame.Header.ReceivedAtUtc));

        bool isLive = frame.Header.Epoch == _producer.CurrentEpoch;

        if (isLive && _resnapshotBudget.TryConsume())
          _producer.RequestReset();
        else if (isLive)
          _logger.LogWarning("Resnapshot budget exhausted; riding out gaps without cycling."
            + "Markers stil recorded.");

      }
      bool snapshotSeen = false;
      IngestionOrigin origin = new(_producer.ShardId, frame.Header.Epoch);

      switch (message) {
        case CoinbaseTradeMessage trades: {
            TradeBatch batch = _tradeBatchMapper.Map(trades);
            pendingTrades.AddRange(
              await _tradeCollectorService.MapAsync(batch, frame.Header.Epoch, ct));
            break;
          }

        case CoinbaseOrderBookMessage book: {
            OrderBookUpdateBatch batch = _updateBatchMapper.Map(book);

            if (batch.Snapshots.Count > 0) {
              pendingSnapshots.AddRange(
                await _bookCollectorService.MapSnapshotAsync(batch, origin, ct));
              snapshotSeen = true;
            }
            if (batch.Updates.Count > 0) {
              pendingUpdates.AddRange(
                await _bookCollectorService.MapUpdatesAsync(batch, origin, ct));
            }
            break;
          }

        case CoinbaseErrorMessage error:
          _logger.LogError("Exchange error: {Message}", error.message);
          break;
      }

      highWater = new Checkpoint(frame.Header.Epoch, frame.Header.LocalSequence);
      
      int totalRows = pendingTrades.Count + pendingUpdates.Count;

      if (snapshotSeen || totalRows >= _options.MaxBatchRows || 
        Stopwatch.GetElapsedTime(lastFlushStamp) >= _options.MaxBatchDelay) {
        await FlushAsync(
          pendingTrades, 
          pendingUpdates, 
          pendingSnapshots, 
          pendingGaps, 
          highWater, ct);

        lastFlushStamp = Stopwatch.GetTimestamp();
        snapshotSeen = false;
      }
    }
  }


  private async Task FlushAsync(
    List<TradeRow> trades,
    List<OrderbookRow> updates,
    List<SnapshotRow> snapshots,
    HashSet<SequenceGap> gaps,
    Checkpoint highWater,
    CancellationToken ct) {
    int counts = trades.Count + updates.Count + snapshots.Count + gaps.Count;
    if (counts > 0) {
      const int maxAttempts = 3;

      for (int attempt = 1; ; attempt++) {
        try {
          await _writer.WriteAsync(trades, updates, snapshots, gaps, ct);
          break;
        }
        catch (Exception ex) when (attempt < maxAttempts && !ct.IsCancellationRequested) {
          _logger.LogWarning(
            ex, "Shard {Shard} batch write attempt {Attempt}/{Max} failed; retrying.",
            _producer.ShardId, attempt, maxAttempts);

          await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), ct);
        }
      }

      trades.Clear();
      snapshots.Clear();
      updates.Clear();
      gaps.Clear();
    }

    await _frameLog.CommitCheckpointAsync(highWater, ct);
  }
}

