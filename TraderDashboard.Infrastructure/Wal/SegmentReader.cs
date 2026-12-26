using Microsoft.Extensions.Logging;
using System.Buffers;
using System.Runtime.CompilerServices;
using TraderDashboard.Application.DTOs;

namespace TraderDashboard.Infrastructure.Wal; 

internal sealed class SegmentReader {
  private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(25);

  private readonly ILogger _logger;
  private readonly DataSignal _signal;

  public SegmentReader(DataSignal signal, ILogger logger) {
    _logger = logger;
    _signal = signal;
  }

  public async IAsyncEnumerable<LoggedFrame> ReadAsync(
    string path,
    long afterLocalSeq,
    Func<bool> isSealed,
    [EnumeratorCancellation] CancellationToken ct) {
    await using var file = new FileStream(
      path,
      new FileStreamOptions {
        Mode = FileMode.Open,
        Access = FileAccess.Read,
        Share = FileShare.ReadWrite,
        Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
        BufferSize = 0
      });

    byte[] buffer = ArrayPool<byte>.Shared.Rent(256 * 1024);
    int start = 0, end = 0;

    try { 
      while (!ct.IsCancellationRequested) {
        bool progressed = true;
        while (progressed) {
          progressed = false;
          
          var window = buffer.AsSpan(start, end - start);
          var status = WalRow.TryRead(
            window, 
            out var header, 
            out var payload, 
            out int consumed);

          if (status == WalRow.DecodeStatus.Ok) {
            int payloadStart = start + payload.Start.Value;
            int payloadEnd = end + payload.End.Value;

            start += consumed;
            progressed = true;

            if (header.LocalSequence <= afterLocalSeq)
              continue;

            yield return new LoggedFrame(
              header,
              buffer.AsMemory(payloadStart, payloadEnd - payloadStart));

            continue;
          }

          if (status == WalRow.DecodeStatus.Corrupt) {
            if (isSealed()) {
              _logger.LogWarning(
                "Torn record in sealed segment {Path} at offset ~{Offset}; stopping.",
                path, file.Position - (end - start));
              
              yield break;
            }

            break;
          }

          break;
        }

        if (start > 0) {
          Buffer.BlockCopy(buffer, start, buffer, 0, end - start);
          end -= start;
          start = 0;
        }

        if (end == buffer.Length) {
          byte[] larger = ArrayPool<byte>.Shared.Rent(buffer.Length * 2);
          Buffer.BlockCopy(buffer, 0, larger, 0, end);
          ArrayPool<byte>.Shared.Return(buffer);
          buffer = larger;
        }

        int read = await file
          .ReadAsync(buffer.AsMemory(end, buffer.Length - end), ct)
          .ConfigureAwait(false);

        if (read > 0) {
          end += read;
          continue;
        }

        if (isSealed() && end == 0)
          yield break;

        if (isSealed() && end > 0) {
          _logger.LogWarning(
            "Segment {Path} ends with {Bytes} incomplete bytes; discarding.",
            path,
            end);
          yield break;
        }

        await _signal.WaitAsync(PollInterval, ct).ConfigureAwait(false);
      }
    }
    finally {
      ArrayPool<byte>.Shared.Return(buffer);
    }
  }

  public static async ValueTask<long> FindTruncationPointAsync(
    string path, CancellationToken ct) {
    await using var file = File.OpenRead(path);

    byte[] buffer = ArrayPool<byte>.Shared.Rent(256*1024);
    long validBytes = 0;
    int start = 0, end = 0;

    try {
      while (true) {
        bool progressed = true;
        
        while (progressed) {
          progressed = false;

          var window = buffer.AsSpan(start, end - start);
          var status = WalRow.TryRead(window, out _, out _, out int consumed);

          if (status == WalRow.DecodeStatus.Ok) {
            start += consumed;
            validBytes += consumed;
            progressed = true;
            continue;
          }
          if (status == WalRow.DecodeStatus.Corrupt)
            return validBytes;
          break;
        }

        if (start > 0) {
          Buffer.BlockCopy(buffer, start, buffer, 0, end - start);
          end -= start;
          start = 0;
        }

        if (end == buffer.Length) {
          byte[] larger = ArrayPool<byte>.Shared.Rent(buffer.Length * 2);
          Buffer.BlockCopy(buffer, 0, larger, 0, end);
          buffer = larger;
        }

        int read = await file
          .ReadAsync(buffer.AsMemory(end, buffer.Length - end), ct)
          .ConfigureAwait(false);

        if (read == 0)
          return validBytes;
        
        end += read;
      }
    }
    finally {
      ArrayPool<byte>.Shared.Return(buffer);
    }
  }
}
