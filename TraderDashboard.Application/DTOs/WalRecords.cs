namespace TraderDashboard.Application.DTOs;

public sealed class DataSignal {
  private readonly SemaphoreSlim _semaphore = new(0, 1);

  public void Set() {
    if (_semaphore.CurrentCount == 0) {
      try {
        _semaphore.Release();
      }
      catch (SemaphoreFullException) { }
    }
  }

  public Task WaitAsync(TimeSpan timeout, CancellationToken ct) =>
    _semaphore.WaitAsync(timeout, ct);
}


public readonly record struct FrameHeader(
  long Epoch,
  long LocalSequence,
  long ReceivedAtUtcTicks
) {
  public DateTime ReceivedAtUtc =>
    new(ReceivedAtUtcTicks, DateTimeKind.Utc);
}


public readonly record struct ExchangeFrame(
  FrameHeader Header,
  ReadOnlyMemory<byte> Payload
);


public readonly record struct LoggedFrame(
  FrameHeader Header,
  ReadOnlyMemory<byte> Payload
);


public readonly record struct Checkpoint(long Epoch, long LocalSequence) {
  public static readonly Checkpoint None = new(0, 0);
}