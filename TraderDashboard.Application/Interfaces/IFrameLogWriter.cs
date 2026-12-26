using TraderDashboard.Application.DTOs;

namespace TraderDashboard.Application.Interfaces; 

public interface IFrameLogWriter : IAsyncDisposable {

  long Epoch { get; }   

  void Append(in FrameHeader header, ReadOnlySpan<byte> payload);

  ValueTask PublishAsync(CancellationToken ct);
}
