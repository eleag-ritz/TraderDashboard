using Microsoft.Extensions.Logging;
using System.Diagnostics;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Infrastructure.Exceptions;
using TraderDashboard.Infrastructure.Interfaces;
using TraderDashboard.Infrastructure.Wal;

namespace TraderDashboard.Infrastructure.Coinbase; 

public sealed class CoinbaseFeedProducer {
  private readonly ShardDefinition _shard;
  private readonly IExchangeConnection _connection;
  private readonly IFrameLog _frameLog;
  private readonly TimeSpan _idleTimeout;
  private readonly TimeSpan _probeInterval;
  private readonly ILogger<CoinbaseFeedProducer> _logger;

  private long _currentEpoch;
  private long _lastFrameStamp;
  private volatile bool _resetRequested;


  public string ShardId => _shard.Id;

  public long CurrentEpoch => Volatile.Read(ref _currentEpoch);

  public CoinbaseFeedProducer(
    ShardDefinition shard, 
    IExchangeConnection connection, 
    IFrameLog frameLog,
    ILogger<CoinbaseFeedProducer> logger,
    TimeSpan? idleTimeout = null, 
    TimeSpan? probeInterval = null) {
    
    ArgumentNullException.ThrowIfNull(shard);
    ArgumentNullException.ThrowIfNull(connection);
    ArgumentNullException.ThrowIfNull(frameLog);
    ArgumentNullException.ThrowIfNull(logger);

    _shard = shard;
    _connection = connection;
    _frameLog = frameLog;
    _logger = logger;
    _idleTimeout = idleTimeout ?? TimeSpan.FromSeconds(30);
    _probeInterval = probeInterval ?? TimeSpan.FromSeconds(5);
  }

  public void RequestReset() => _resetRequested = true;

  public async Task RunAsync(CancellationToken ct) {
    int backoffSeconds = 1;

    while (!ct.IsCancellationRequested) {
      try {
        long epoch = await _frameLog.AllocateEpochAsync(ct);

        await _connection.ConnectAsync(epoch, ct);
        await _connection.SubscribeAsync(_shard.Products, _shard.Channels, ct);

        await using IFrameLogWriter writer = await _frameLog.BeginEpochAsync(epoch, ct);

        Volatile.Write(ref _currentEpoch, epoch);
        Volatile.Write(ref _lastFrameStamp, Stopwatch.GetTimestamp());

        _resetRequested = false;
        backoffSeconds = 1;

        _logger.LogInformation(
          "Shard {Shard} live on epoch {Epoch} ({Products}).",
          _shard.Id, epoch, String.Join(",", _shard.Products));

        await PumpWithMonitorAsync(writer, ct);
      }
      catch (OperationCanceledException) when (ct.IsCancellationRequested) {
        throw;
      }
      catch (Exception ex) {
        _logger.LogError(
          ex, "Shard {Shard} dropped. Reconnecting in {Secs}s.", _shard.Id, backoffSeconds);

        await Task.Delay(TimeSpan.FromSeconds(backoffSeconds), ct);
        backoffSeconds = Math.Min(backoffSeconds*2, 30);
      }
    }
  }
  
  private async Task PumpWithMonitorAsync(IFrameLogWriter writer, CancellationToken ct) {
    using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
    Task pump = PumpAsync(writer, linked.Token);
    Task monitor = MonitorAsync(linked.Token);

    await Task.WhenAny(pump, monitor);
    await linked.CancelAsync();

    try {
      await Task.WhenAll(pump, monitor);
    }
    catch (OperationCanceledException) { }
    
  }

  private async Task PumpAsync(IFrameLogWriter writer, CancellationToken ct) {
    while (!ct.IsCancellationRequested) {
      if (_resetRequested) {
        _logger.LogWarning("Shard {Shard} cycling on epoch {Epoch} (gap detected).",
          _shard.Id, writer.Epoch);
        return;
      }
      ExchangeFrame frame = await _connection.ReadFrameAsync(ct);

      Volatile.Write(ref _lastFrameStamp, Stopwatch.GetTimestamp());

      writer.Append(frame.Header, frame.Payload.Span);
      await writer.PublishAsync(ct);
    }
  }

  private async Task MonitorAsync(CancellationToken ct) {
    while (!ct.IsCancellationRequested) {
      await Task.Delay(_probeInterval, ct);

      TimeSpan idle = Stopwatch.GetElapsedTime(Volatile.Read(ref _lastFrameStamp));

      if (idle > _idleTimeout) {
        throw new ConnectionException(
          $"Shard {_shard.Id} silent for {idle.TotalSeconds:F0}s " +
          $"(limit {_idleTimeout.TotalSeconds:F0}s); assuming dead socket.");
      }
    }
  }
}