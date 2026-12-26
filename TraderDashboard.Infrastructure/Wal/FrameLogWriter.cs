using Microsoft.Extensions.Logging;
using System.Buffers;
using System.IO.Pipelines;
using System.Threading.Channels;
using TraderDashboard.Application.DTOs;

namespace TraderDashboard.Infrastructure.Wal;

internal sealed class FrameLogWriter {
  private readonly Pipe _pipe;
  private readonly FileStream _file;
  private readonly ILogger _logger;
  private readonly CancellationTokenSource _shutdown = new();
  private readonly Thread _flushThread;
  private readonly DataSignal _signal;
  private readonly TaskCompletionSource _flushCompleted =
    new(TaskCreationOptions.RunContinuationsAsynchronously);


  private readonly record struct Mark(long BytesOffset, long LocalSequence);

  private readonly Channel<Mark> _marks = Channel.CreateUnbounded<Mark>(
    new UnboundedChannelOptions {
      SingleReader = true,
      SingleWriter = true,
    }
  );

  private long _appendBytes;
  private long _durableLocalSequence;
  private long _durableBytes;

  private long DurableLocalSequence => Volatile.Read(ref _durableLocalSequence);

  public long Epoch { get; }

  public FrameLogWriter(
    long epoch,
    string path,
    string shardId,
    DataSignal dataSignal,
    ILogger logger,
    int pauseWriterThreshold = 32 * 1024 * 1024,
    int resumeWriterThreshold = 8 * 1024 * 1024) {

    Epoch = epoch;
    _signal = dataSignal;
    _logger = logger;

    Directory.CreateDirectory(Path.GetDirectoryName(path)!);

    _file = new FileStream(path, new FileStreamOptions {
      Mode = FileMode.OpenOrCreate,
      Access = FileAccess.Write,
      Share = FileShare.Read,
      Options = FileOptions.SequentialScan,
      BufferSize = 0
    });

    _file.Seek(0, SeekOrigin.End);
    _appendBytes = _durableBytes = _file.Position;

    _pipe = new (new PipeOptions(
        pauseWriterThreshold: pauseWriterThreshold,
        resumeWriterThreshold: resumeWriterThreshold,
        useSynchronizationContext: false
    ));

    _flushThread = new Thread(FlushLoop) {
      IsBackground = true,
      Name = $"wal-flush-{shardId}-{epoch}"
    };

    _flushThread.Start();
  }

  public void Append(in FrameHeader header, ReadOnlySpan<byte> payload) {
    int total = WalRow.SizeOf(payload.Length);

    Span<byte> span = _pipe.Writer.GetSpan(total);

    WalRow.Write(span, header, payload);

    _pipe.Writer.Advance(total);

    _appendBytes += total;
    _marks.Writer.TryWrite(new Mark(_appendBytes, header.LocalSequence));

  }

  public async ValueTask PublishAsync(CancellationToken ct) {
    ValueTask<FlushResult> flush = _pipe.Writer.FlushAsync(ct);

    if (flush.IsCompletedSuccessfully) {
      _ = flush.Result;
      return;
    }

    _logger.LogCritical(
      "WAL backpressure on epoch {Epoch}: disk cannot keep up with the feed.", Epoch);

    await flush.ConfigureAwait(false);
  }

  public void AdvanceDurableWaterMark() {
    long durable = _durableLocalSequence;

    while (!_marks.Reader.TryPeek(out Mark mark) && mark.BytesOffset <= _durableBytes) {
      _marks.Reader.TryRead(out _);
      durable = mark.LocalSequence; 
    }

    Volatile.Write(ref _durableLocalSequence, durable);
  }

  public async ValueTask DisposeAsync() {
    await _pipe.Writer.CompleteAsync().ConfigureAwait(false);

    try {
      await _flushCompleted.Task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
    }
    catch (TimeoutException) {
      _logger.LogError("WAL flush thread did not drain within 10s on epoch {Epoch}", Epoch);
    }
    catch (Exception ex) {
      _logger.LogError(ex, "WAL flush thread faulted during shutdown of epoch {Epoch}", Epoch);
    }

    _shutdown.Cancel();
    _flushThread.Join(TimeSpan.FromSeconds(2));
    _shutdown.Dispose();

    _file.Flush(flushToDisk: true);
    await _file.DisposeAsync().ConfigureAwait(false);

    _signal.Set();
  }

  private void FlushLoop() {
    try {
      while (true) {
        ReadResult read = _pipe.Reader
          .ReadAsync(_shutdown.Token)
          .AsTask()
          .GetAwaiter()
          .GetResult();

        ReadOnlySequence<byte> buffer = read.Buffer;

        if (!buffer.IsEmpty) {
          foreach (ReadOnlyMemory<byte> segment in buffer) {
            _file.Write(segment.Span);
          }

          _file.Flush(flushToDisk: true);

          _durableBytes += buffer.Length;
          AdvanceDurableWaterMark();
        }

        _pipe.Reader.AdvanceTo(buffer.End);

        _signal.Set();

        if (read.IsCompleted && buffer.IsEmpty)
          break;
      }
      _flushCompleted.TrySetResult();
    }
    catch (OperationCanceledException) {
      _flushCompleted.TrySetResult();
    }
    catch (Exception ex) {
      _logger.LogCritical(ex, "WAL flush thread failed on epoch {Epoch}", Epoch);
    }
    finally {
      _pipe.Reader.Complete();
    }
  }
}





