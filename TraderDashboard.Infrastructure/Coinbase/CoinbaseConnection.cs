using Microsoft.Extensions.Logging;
using System.Buffers;
using System.Net.WebSockets;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Infrastructure.Exceptions;
using TraderDashboard.Infrastructure.Interfaces;

namespace TraderDashboard.Infrastructure.Coinbase;


public sealed class CoinbaseSocketConnection : IExchangeConnection {
  private readonly IExchangeSessionProtocol _protocol;
  private readonly ILogger<CoinbaseSocketConnection> _logger;

  private ClientWebSocket? _socket;
  private long _epoch;
  private long _localSeq;

  private readonly ArrayBufferWriter<byte> _buffer = new(initialCapacity: 64 * 1024);

  public string Exchange => _protocol.Exchange;

  public CoinbaseSocketConnection(
    IExchangeSessionProtocol protocol, 
    ILogger<CoinbaseSocketConnection> logger) {
    _protocol = protocol;
    _logger = logger;
  }

  public async ValueTask ConnectAsync(long epoch, CancellationToken ct) {
    _socket?.Dispose();
    _socket = new ClientWebSocket();
    _protocol.ConfigureSocket(_socket);

    await _socket.ConnectAsync(_protocol.Endpoint, ct).ConfigureAwait(false);

    if (_socket.State is not WebSocketState.Open)
      throw new ConnectionException($"Connected but state is {_socket.State}.");

    _epoch = epoch;
    _localSeq = 0;
    _buffer.Clear();
  }

  public async ValueTask SubscribeAsync(
    IReadOnlyList<string> products,
    IReadOnlyList<string> channels,
    CancellationToken ct) {

    ClientWebSocket socket = _socket ?? throw new ConnectionException("Not connected.");

    IReadOnlyList<ReadOnlyMemory<byte>> frames = await _protocol
      .BuildSubscribeFramesAsync(products, channels, ct)
      .ConfigureAwait(false);

    foreach (ReadOnlyMemory<byte> frame in frames) {
      await socket.SendAsync(frame, messageType:WebSocketMessageType.Text,true, ct);

      if (_protocol.SubscribeSpacing > TimeSpan.Zero)
        await Task.Delay(_protocol.SubscribeSpacing, ct).ConfigureAwait(false);
    }

    _logger.LogInformation(
      "Sent {Count} subscribe frame(s) for {Products} / {Channels}.",
      frames.Count, string.Join(",", products), string.Join(",", channels));

  }

  public async ValueTask<ExchangeFrame> ReadFrameAsync(CancellationToken ct) {
    ClientWebSocket socket = _socket ?? throw new ConnectionException("Not connected.");
    _buffer.Clear();

    ValueWebSocketReceiveResult result;

    do {
      Memory<byte> memory = _buffer.GetMemory(sizeHint: 8 * 1024);
      result = await socket.ReceiveAsync(memory, ct).ConfigureAwait(false);

      if (result.MessageType is WebSocketMessageType.Close)
        throw new ConnectionException(
          $"Remote closed: {socket.CloseStatus} {socket.CloseStatusDescription}");

      if (result.MessageType is not WebSocketMessageType.Text)
        throw new ConnectionException($"Unexpected message type: {result.MessageType}");

      _buffer.Advance(result.Count);

    } while (!result.EndOfMessage);

    return new ExchangeFrame(
      new FrameHeader(_epoch, _localSeq, DateTime.UtcNow.Ticks),
      _buffer.WrittenMemory);
  }

  public bool TryReadSubscriptionConfirmation(
    ReadOnlySpan<byte> payload,
    out IReadOnlyList<string> channel) => 
    _protocol.TryReadSubscriptionConfirmation(payload, out channel);

  public ValueTask DisposeAsync(CancellationToken ct) {
    _socket?.Dispose();
    _socket = null;

    return ValueTask.CompletedTask;
  }

}