using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;
using TraderDashboard.Application.Delegates;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Coinbase.Requests.Subscribe;
using TraderDashboard.Infrastructure.Coinbase.Requests.Unsubscribe;
using TraderDashboard.Infrastructure.Configuration;
using TraderDashboard.Infrastructure.Exceptions;
using TraderDashboard.Infrastructure.Interfaces;

namespace TraderDashboard.Infrastructure.Coinbase;


public sealed class CoinbaseFeedConsumer {

  private readonly IFrameLog _frameLog;
  private readonly IExchangeParser _parser;
  private readonly IExchangeConnection _connection;

  private readonly CoinbaseFeedOptions _options;

  private readonly ILogger<CoinbaseFeedConsumer> _logger;

  // Mappers
  private readonly IMessageMapper<CoinbaseTradeMessage, TradeBatch> _tradeBatchMapper;
  private readonly IMessageMapper<CoinbaseOrderBookMessage, OrderBookUpdateBatch> _orderBookBatchMapper;

  // Event Handlers
  public event MessageHandler<TradeBatch>? TradeBatchReceived;
  public event MessageHandler<OrderBookUpdateBatch>? OrderBookBatchReceived;

  private DateTimeOffset? _lastHeartbeat;
  public DateTimeOffset? LastHeartbeat => _lastHeartbeat;

  // Semaphore
  private readonly SemaphoreSlim _reconnectLock = new SemaphoreSlim(1,1);

  // Subscriptions
  private readonly HashSet<string> _confirmedSubscriptions =
    new(StringComparer.OrdinalIgnoreCase);

  public CoinbaseFeedConsumer(
    IOptions<CoinbaseFeedOptions> options,
    IExchangeConnection connection,
    IExchangeParser parser,
    ILogger<CoinbaseFeedConsumer> logger,
    IMessageMapper<CoinbaseTradeMessage, TradeBatch> tradeBatchMapper,
    IMessageMapper<CoinbaseOrderBookMessage, OrderBookUpdateBatch> orderBookBatchMapper
  ) {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(connection);

    _options = options.Value;
    _connection = connection;

    _parser = parser ?? throw new ArgumentNullException(nameof(parser));
    _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    _tradeBatchMapper = tradeBatchMapper ?? throw new ArgumentNullException(nameof(tradeBatchMapper));
    _orderBookBatchMapper = orderBookBatchMapper ?? throw new ArgumentNullException(nameof(orderBookBatchMapper));

  }

  public async Task SubscribeAsync(CancellationToken ct) {
    _logger.LogInformation("Products: {products}", _options.Products);
    _logger.LogInformation("Channels: {channels}", _options.Channels);
    foreach (var channel in _options.Channels) {

      CoinbaseSubscribeRequest request = channel switch {
        CoinbaseChannel.Trades => new CoinbaseSubscribeTradesRequest(_options.Products),
        CoinbaseChannel.OrderBook => new CoinbaseSubscribeLevel2Request(_options.Products),
        CoinbaseChannel.Heartbeat => new CoinbaseSubscribeHeartbeatRequest(),
        _ => throw new NotSupportedException($"Unsupported Coinbase channel: {channel}")
      };

      string json = JsonSerializer.Serialize(request, request.GetType());
      _logger.LogInformation("Sending Coinbase subscription: {Json}", json);

      await _connection.(json, ct);
    }
  }

  public async Task UnsubscribeAsync(CancellationToken ct) {
    foreach (var channel in _options.Channels) {
      CoinbaseUnsubscribeRequest request = channel switch {
        CoinbaseChannel.Trades => new CoinbaseUnsubscribeTradesRequest(_options.Products),
        CoinbaseChannel.OrderBook => new CoinbaseUnsubscribeLevel2Request(_options.Products),
        CoinbaseChannel.Heartbeat => new CoinbaseUnsubscribeHeartbeatRequest(),
        _ => throw new NotSupportedException($"Unsupported Coinbase channel: {channel}")
      };
      string json = JsonSerializer.Serialize(request);

      await _connection.SendAsync(json, ct);
    }
  }

  public async Task StartAsync(CancellationToken ct) {
    while (!ct.IsCancellationRequested) {
      try {
        _confirmedSubscriptions.Clear();

        var connectionId = await _connection.ConnectAsync(ct);
        _logger.LogInformation("Exchange feed connected.");

        await SubscribeAsync(ct);
        _logger.LogInformation("Subscription request sent.");

        await Task.WhenAll(
          ReceiveLoopAsync(ct),
          HeartbeatMonitorAsync(ct)
        );
      }
      catch (OperationCanceledException) {
        throw;
      }
      catch (ConnectionException ex) {
        _logger.LogError(
          ex,
          "Feed entered an invalid connection state. Attempting reconnection"
        );
        await ResetConnectionAsync(ct);
      }
    }
  }

  public async Task StopAsync(CancellationToken ct) {
    await UnsubscribeAsync(ct);

    await _connection.DisconnectAsync(ct);

    _logger.LogInformation("Exchange feed stopped.");
  }

  public async Task ReceiveLoopAsync(CancellationToken ct) {
    while (!ct.IsCancellationRequested) {
      var payload = await _connection.ReceiveAsync(ct);
      _logger.LogInformation("Coinbase message: {Message}", payload);

      ExchangeMessage message;
      try {
        message = _parser.Parse(payload);
      }
      catch (Exception ex) {
        _logger.LogError(
            ex,
            "Failed to parse Coinbase message.");
        throw;
      }

      _logger.LogInformation(
        "Parsed Coinbase message: {MessageType}",
        message.GetType().Name);

      await HandleMessage(message, ct);
    }
  }


  private async Task ResetConnectionAsync(CancellationToken ct) {
    await _reconnectLock.WaitAsync(ct);

    try {
      _logger.LogInformation(
        "Attempting to reconnect in {Delay} seconds.",
        _options.ReconnectDelay);
      
      await Task.Delay(_options.ReconnectDelay, ct);

      await _connection.DisconnectAsync(ct);
      
      _logger.LogInformation("Successfully reconnected.");
    }
    finally {
      _reconnectLock.Release();
    }

  }

  private async Task HeartbeatMonitorAsync(CancellationToken ct) {
    while (!ct.IsCancellationRequested) {
      await Task.Delay(_options.HeartbeatCheckInterval, ct);

      if (_lastHeartbeat is null) {
        continue;
      }
      if (DateTimeOffset.UtcNow - _lastHeartbeat > _options.HeartbeatTimeout) {
        _logger.LogError("Heartbeat timeout. Last heartbeat at {LastHeartbeat}", 
          _lastHeartbeat);
        throw new ConnectionException("Heartbeat timeout.");

      }
    }
  }

  private async Task HandleMessage(
    ExchangeMessage message,
    CancellationToken ct
  ) {
    switch (message) {
      case CoinbaseTradeMessage trade:
        
    }
  }

  #region Message Handlers

  private async Task HandleTrades(
    CoinbaseTradeMessage message,
    CancellationToken ct
  ) {
    TradeBatch batch =_tradeBatchMapper.Map(message);
    
    if (TradeBatchReceived is not null) {
      _logger.LogInformation(
        "Trades handled with batch containing {n_trades}", 
        batch.Trades.Count);

      await TradeBatchReceived(batch, ct);
    }
  }

  private async Task HandleOrderBook(
    CoinbaseOrderBookMessage message,
    CancellationToken ct
  ) {
    OrderBookUpdateBatch batch = _orderBookBatchMapper.Map(message);

    if (OrderBookBatchReceived is not null) {
      await OrderBookBatchReceived(batch, ct);
    }
  }

  private Task HandleHeartbeat(
    CoinbaseHeartbeatMessage message,
    CancellationToken ct
  ) {
    _lastHeartbeat = message.Timestamp;

    _logger.LogInformation(
      "Heartbeat received '{LastHeartbeat}'", 
      _lastHeartbeat
    );
    return Task.CompletedTask;
  }

  private void HandleError(CoinbaseErrorMessage error) {
    _logger.LogError(error.message);
  }

  private Task HandleSubscription(
    CoinbaseSubscriptionMessage message,
    CancellationToken ct
  ) {
    _logger.LogInformation("Coinbase subscription message received: {message}", message);

    var expectedChannels = _options.Channels
      .Select(ToProtocolString)
      .ToHashSet(StringComparer.OrdinalIgnoreCase);

    var subscriptions = message.Events
      .SelectMany(x => x.Subscriptions)
      .ToDictionary(s => s.Key, s => s.Value, StringComparer.OrdinalIgnoreCase);

    foreach (var (protocolChannel, values) in subscriptions) {

      if (!expectedChannels.Contains(protocolChannel)) {
        _logger.LogError(
          "Received unexpected subscription channel '{Channel}'.", 
          protocolChannel);
        throw new ConnectionException(
          $"Unexpected subscription channel '{protocolChannel}'.");
      }

      if (RequiresProducts(protocolChannel)) {
        var expectedProducts = _options.Products.ToHashSet();
        var receivedProducts = values.ToHashSet();

        if (!expectedProducts.SetEquals(receivedProducts)) {
          _logger.LogError(
            "Subscription mismatch for {channel}." +
            "Expected products: {Expected}. Received: {Received}.",
            protocolChannel, expectedProducts, receivedProducts);
          throw new ConnectionException(
            $"Subscription products do not match for '{protocolChannel}'.");
        }
      }
      _confirmedSubscriptions.Add(protocolChannel);
    }

    if (expectedChannels.IsSubsetOf(_confirmedSubscriptions)) {
      _logger.LogInformation("All Coinbase subscriptions confirmed.");
    }

    return Task.CompletedTask;
  }

  #endregion Message Handlers

  private static bool RequiresProducts(string channel)
    => channel is "market_trades" or "level2";

  private static string ToProtocolString(CoinbaseChannel channel) =>
    channel switch {
      CoinbaseChannel.OrderBook => "level2",
      CoinbaseChannel.Trades => "market_trades",
      CoinbaseChannel.Heartbeat => "heartbeats",
      CoinbaseChannel.Subscription => "subscriptions",
      _ => throw new ArgumentOutOfRangeException(nameof(channel))
    };
}


