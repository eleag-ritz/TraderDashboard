using TraderDashboard.Application.DTOs;

namespace TraderDashboard.Application.Interfaces; 

public interface IFrameLog {
  ValueTask RecoverAsync(CancellationToken ct);

  ValueTask<long> AllocateEpochAsync(CancellationToken ct);

  ValueTask<IFrameLogWriter> BeginEpochAsync(long epoch, CancellationToken ct);

  ValueTask<Checkpoint> ReadCheckpointAsync(CancellationToken ct);
  IAsyncEnumerable<LoggedFrame> ReadFrameAsync(Checkpoint from, CancellationToken ct);

  ValueTask CommitCheckpointAsync(Checkpoint checkpoint, CancellationToken ct);
}
