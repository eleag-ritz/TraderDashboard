using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Coinbase;
using TraderDashboard.Infrastructure.Interfaces;

namespace TraderDashboard.Infrastructure.Wal;

public sealed record ShardDefinition(
  string Id,
  Exchange Exchange,
  IReadOnlyList<string> Products,
  IReadOnlyList<string> Channels) {

  public string LogDirectoryName => Id.Replace('/', '-').Replace('\\', '-');
}


public sealed class ShardPipeLine: IAsyncDisposable {
  private readonly CoinbaseFeedProducer _producer;
  private readonly ConsumerFeed _consumer;

  private readonly IFrameLog _log;
  private readonly ILogger<ShardPipeLine> _logger;


  public string ShardId { get; }

  public ShardPipeLine(
    ShardDefinition shard,
    CoinbaseFeedProducer producer,
    ConsumerFeed consumer,
    IFrameLog log,
    ILogger<ShardPipeLine> logger) {
    ShardId = shard.Id;
    _producer = producer;
    _consumer = consumer;
    _log = log;
    _logger = logger;
  }

  public async Task RunAsync(CancellationToken ct) {
    await _log.RecoverAsync(ct);

    using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct);

    Task producer =_producer.RunAsync(linked.Token);
    Task consumer = _consumer.RunAsync(linked.Token);

    Task finished = await Task.WhenAny(producer, consumer);

    if (finished.IsFaulted) {
      _logger.LogCritical(
        finished.Exception,
        "Shard {Shard}: {Task} failed.", 
        ShardId, finished == producer ? "producer" : "consumer");
    }
    await linked.CancelAsync();

    try {
      await Task.WhenAll(producer, consumer);
    }
    catch (OperationCanceledException) { }
  }

  public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public sealed class ShardedIngestionHostedService: BackgroundService {
  private readonly IReadOnlyList<ShardDefinition> _shards;
  private readonly Func<ShardDefinition, ShardPipeLine> _factory;
  private readonly ILogger<ShardedIngestionHostedService> _logger;

  public ShardedIngestionHostedService(
    IReadOnlyList<ShardDefinition> shards, 
    Func<ShardDefinition, ShardPipeLine> factory, 
    ILogger<ShardedIngestionHostedService> logger) {
    _shards = shards;
    _factory = factory;
    _logger = logger;
  }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
    _logger.LogInformation(
      "Starting {Count} shard(s): {Shards}",
      _shards.Count, String.Join(", ", _shards.Select(s => s.Id)));

    IEnumerable<Task> runners = _shards.Select(
      shard => SuperviseAsync(shard, stoppingToken));

    await Task.WhenAll(runners);
  }

  private async Task SuperviseAsync(ShardDefinition shard, CancellationToken ct) {
    int backoffSeconds = 1;

    while (!ct.IsCancellationRequested) {
      try {
        await using ShardPipeLine pipeline = _factory(shard);
        await pipeline.RunAsync(ct);

        if (!ct.IsCancellationRequested) {
          _logger.LogWarning("Shard {Shard} exited unexpectedly.", shard.Id);
        }

        backoffSeconds = 1;
      }
      catch (Exception ex) {
        _logger.LogError(ex, "Shard {Shard} pipeline failed; restarting in {Second}s",
          shard.Id, backoffSeconds);
      }

      try {
        await Task.Delay(TimeSpan.FromSeconds(backoffSeconds), ct);
      }
      catch (OperationCanceledException) { return; }

      backoffSeconds = Math.Min(backoffSeconds * 2, 60);
    }
  }
}


public sealed class ShardPipelineFactory {
  private readonly string _walRoot;
  private readonly IServiceProvider _services;
  private readonly ILoggerFactory _loggerFactory;

  public ShardPipelineFactory(
    string walRoot, 
    IServiceProvider services, 
    ILoggerFactory loggerFactory) {
    _walRoot = walRoot;
    _services = services;
    _loggerFactory = loggerFactory;
  }

  public ShardPipeLine Create(ShardDefinition shard) {
    var log = new FileFrameLog(
      new FileFrameLogOptions {
        Directory = Path.Combine(_walRoot, shard.LogDirectoryName),
        Exchange = shard.Exchange,
        ShardId = shard.Id,
      }, _loggerFactory.CreateLogger<FileFrameLog>());

    IExchangeConnection connection = CreateConnection(shard);

    var producer = new CoinbaseFeedProducer(
      shard, 
      connection, 
      log, 
      _loggerFactory.CreateLogger<CoinbaseFeedProducer>());

    var consumer = new ConsumerFeed(
      log,
      _services.GetRequiredService<IExchangeParser>(),
      _services.GetRequiredService<ITradeCollectorService>(),
      _services.GetRequiredService<ITradeRepository>(),
      _services.GetRequiredService<ISequenceGapRepository>(),
      new CoinbaseSequenceValidator(),
      _services.GetRequiredService<IMessageMapper<CoinbaseTradeMessage,TradeBatch>>(),
      producer, 
      new FeedConsumerOptions(),
      _loggerFactory.CreateLogger<ConsumerFeed>());

    return new ShardPipeLine(
      shard,
      producer,
      consumer,
      log,
      _loggerFactory.CreateLogger<ShardPipeLine>());
  }

  private IExchangeConnection CreateConnection(ShardDefinition shard) {
    throw new NotImplementedException();
  }
}