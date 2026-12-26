using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Reflection;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Application.Interfaces.Caches;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.Entities;
using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Application.Services; 

public sealed class InitializationHostedService : BackgroundService {

  private readonly ICollectorRepository _collectorRepository;
  private readonly ICollectorContext _collectorContext;

  private readonly IExchangeRepository _exchangeRepository;
  private readonly IExchangeCache _exchangeCache;

  private readonly IInstrumentRepository _instrumentRepository;
  private readonly IInstrumentCache _instrumentCache;

  private readonly IExchangeFeed _exchangeFeed;

  private readonly ITradeCollectorService _tradeCollectorService;

  private readonly ILogger<InitializationHostedService> _logger;

  public InitializationHostedService(
    ICollectorRepository collectorRepository, 
    ICollectorContext collectorContext, 
    IExchangeRepository exchangeRepository, 
    IExchangeCache exchangeCache, 
    IInstrumentRepository instrumentRepository, 
    IInstrumentCache instrumentCache, 
    IExchangeFeed exchangeFeed, 
    ITradeCollectorService tradeCollectorService, 
    ILogger<InitializationHostedService> logger
  ) {
    _collectorRepository = collectorRepository;
    _collectorContext = collectorContext;
    _exchangeRepository = exchangeRepository;
    _exchangeCache = exchangeCache;
    _instrumentRepository = instrumentRepository;
    _instrumentCache = instrumentCache;
    _exchangeFeed = exchangeFeed;
    _tradeCollectorService = tradeCollectorService;
    _logger = logger;
  }

  protected override async Task ExecuteAsync(CancellationToken ct) {
    bool faulted = false;
    Guid collectorId = Guid.Empty;
    try {
      var collector = new Collector(
        id: Guid.CreateVersion7(),
        hostname: Environment.MachineName,
        version: Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown",
        startedAt: DateTimeOffset.UtcNow,
        status: CollectorStatus.Starting
      );

      await _collectorRepository.RegisterAsync(collector, ct);

      collectorId = collector.Id;

      _collectorContext.Initialize(collectorId);

      var exchanges = await _exchangeRepository.GetMappingsAsync(ct);
      _exchangeCache.Load(exchanges);

      var instruments = await _instrumentRepository.GetMappingsAsync(ct);
      _instrumentCache.Load(instruments);

      _exchangeFeed.TradeBatchReceived += _tradeCollectorService.HandleTradeBatchAsync;

      await _collectorRepository.UpdateStatusAsync(collector.Id, CollectorStatus.Running, ct);

      await _exchangeFeed.StartAsync(ct);
    }
    catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    catch (Exception ex) {
      faulted = true;
      _logger.LogCritical(ex, "Collector initialization failed.");
      throw;
    }
    finally {
      if (collectorId != Guid.Empty) {
        try {
          await _collectorRepository.MarkStoppedAsync(
            collectorId, 
            faulted ? CollectorStatus.Faulted : CollectorStatus.Stopped, 
            CancellationToken.None
          );
        }
        catch (Exception ex) {
          _logger.LogError(ex, 
            "Failed to mark collector {CollectorId} as stopped.", collectorId);
        }
      }
    }
  }
}
