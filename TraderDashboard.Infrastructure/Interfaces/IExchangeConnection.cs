using System.Net.WebSockets;
using TraderDashboard.Application.DTOs;   

namespace TraderDashboard.Infrastructure.Interfaces;


public interface IExchangeConnection {

 
  ValueTask ConnectAsync(long epoch, CancellationToken ct);

  ValueTask SubscribeAsync( 
    IReadOnlyList<string> products, 
    IReadOnlyList<string> channels,
    CancellationToken ct);
  
  ValueTask<ExchangeFrame> ReadFrameAsync(CancellationToken ct);

}

public interface IExchangeSessionProtocol {
  string Exchange { get; }
  Uri Endpoint { get; }
  TimeSpan SubscribeSpacing { get; }

  void ConfigureSocket(ClientWebSocket socket);

  ValueTask<IReadOnlyList<ReadOnlyMemory<byte>>> BuildSubscribeFramesAsync(
    IReadOnlyList<string> products,
    IReadOnlyList<string> channels,
    CancellationToken ct);

  bool TryReadSubscriptionConfirmation(
    ReadOnlySpan<byte> payload,
    out IReadOnlyList<string> channels);
}