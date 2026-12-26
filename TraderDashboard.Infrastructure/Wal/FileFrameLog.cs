using System.IO.Hashing;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Domain.ValueObjects;
using static System.Buffers.Binary.BinaryPrimitives;

namespace TraderDashboard.Infrastructure.Wal; 


public sealed class FileFrameLogOptions {
  public required string Directory { get; init; } 
  public required Exchange Exchange { get; init; }
  public required string ShardId { get; init; }
}


public sealed class FileFrameLog : IFrameLog {
  public readonly FileFrameLogOptions _options;
  private readonly ILogger<FileFrameLog> _logger;

  private readonly DataSignal _signal = new();
  private readonly SegmentReader _reader;
  private readonly string _checkpointPath;

  private volatile FrameLogWriter? _current;

  public FileFrameLog(
    FileFrameLogOptions options, 
    ILogger<FileFrameLog> logger) {
    _options = options;
    _logger = logger;
    _reader = new(_signal, logger);

    Directory.CreateDirectory(_options.Directory);
    _checkpointPath = Path.Combine(_options.Directory, $"{_options.Exchange}.checkpoint");
  }

  private string SegmentPath(long epoch) =>
    Path.Combine(_options.Directory, $"{_options.Exchange}-{epoch:D10}.wal");

  private List<long> DiscoverEpochs() {
    var epochs = new List<long>();

    foreach (string file in Directory
      .EnumerateFiles(_options.Directory, $"{_options.Exchange}-*.wal")) {
      string stem = Path.GetFileNameWithoutExtension(file);
      int dash = stem.LastIndexOf('-');

      if (dash >= 0 & long.TryParse(stem[(dash+1)..], out long epoch))
        epochs.Add(epoch);
    }
    epochs.Sort();

    return epochs;
  }

  public async ValueTask RecoverAsync(CancellationToken ct) {
    var epochs = DiscoverEpochs();

    if (epochs.Count == 0) {
      _logger.LogInformation("No WAL segments found; starting clean.");
      return;
    }

    long newest = epochs[^1];
    string path = SegmentPath(newest);

    long valid = await SegmentReader.FindTruncationPointAsync(path, ct).ConfigureAwait(false);

    long actual = new FileInfo(path).Length;

    if (valid < actual) {
      _logger.LogWarning(
        "Truncating segment {Path}: {Actual} bytes on disk, {Valid} valid. "
        + "Discarding {Torn} bytes from an interrupted write.",
        path, actual, valid, actual - valid);

      using var file = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None);
      
      file.SetLength(valid);
      file.Flush(flushToDisk: true);
    }

    var checkpoint = await ReadCheckpointAsync(ct).ConfigureAwait(false);

    _logger.LogInformation(
      "WAL recovered. { Segments} segment(s), newest epoch { Epoch}. "
      + "Resuming from checkpoint (epoch {CpEpoch}, seq {CpSeq}).",
      epochs.Count, newest, checkpoint.Epoch, checkpoint.LocalSequence);
  }

  public ValueTask<long> AllocateEpochAsync(CancellationToken ct) {
    var epochs = DiscoverEpochs();

    long next = epochs.Count == 0 ? 1 : epochs[^1] + 1;

    return ValueTask.FromResult(next);
  }

  public ValueTask<IFrameLogWriter> BeginEpochAsync(long epoch, CancellationToken ct) {
    var writer = new FrameLogWriter(epoch, SegmentPath(epoch), _signal, _logger);
    _current = writer;

    _logger.LogInformation("Opened WAL segment for epoch {Epoch}.", epoch);

    return ValueTask.FromResult<IFrameLogWriter>(writer);
  }


  public async IAsyncEnumerable<LoggedFrame> ReadFrameAsync(
    Checkpoint from,
    [EnumeratorCancellation] CancellationToken ct) {
    long epoch = from.Epoch;
    long afterSeq = from.LocalSequence;

    while (!ct.IsCancellationRequested) {
      var epochs = DiscoverEpochs();
      if (epochs.Count == 0) {
        await _signal.WaitAsync(TimeSpan.FromMilliseconds(100), ct).ConfigureAwait(false);
        continue;
      }

      long target = -1;
      foreach (long candidate in epochs) {
        if (candidate >= epoch) {
          target = candidate;
          break;
        }
      }

      if (target < 0) {
        await _signal.WaitAsync(TimeSpan.FromMilliseconds(100), ct).ConfigureAwait(false);
        continue;
      }

      if (target != epoch) {
        epoch = target;
        afterSeq = 0;
      }

      long reading = epoch;

      bool isSealed() {
        var current = _current;
        if (current is not null && current.Epoch > reading)
          return true;
        var latest = DiscoverEpochs();
        return latest.Count > 0 && latest[^1] > reading;
      }

      await foreach (var frame in _reader
        .ReadAsync(SegmentPath(reading), afterSeq, isSealed, ct)
        .ConfigureAwait(false)) {
        afterSeq = frame.Header.LocalSequence;
        yield return frame;
      }

      var refreshed = DiscoverEpochs();
      long next = -1;

      foreach (long candidate in refreshed) {
        if (candidate > reading) {
          next = candidate;
          break;
        }
      }

      if (next < 0) {
        await _signal.WaitAsync(TimeSpan.FromMilliseconds(100), ct).ConfigureAwait(false);
        continue;
      }

      epoch = next;
      afterSeq = 0;
    }
  }


  private const uint CheckpointMagic = 0x314B4843;

  public async ValueTask<Checkpoint> ReadCheckpointAsync(CancellationToken ct) {
    if (!File.Exists(_checkpointPath))
      return Checkpoint.None;

    byte[] bytes = await File
      .ReadAllBytesAsync(_checkpointPath, ct)
      .ConfigureAwait(false);

    if (bytes.Length != 24) {
      _logger.LogWarning("Checkpoint file is malformed; starting from zero.");
      
      return Checkpoint.None;
    }

    if (ReadUInt32LittleEndian(bytes) != CheckpointMagic ||
      Crc32.HashToUInt32(bytes.AsSpan(0, 20)) != ReadUInt32LittleEndian(bytes.AsSpan(20))) {
      _logger.LogWarning("Checkpoint file failed validation; starting from zero.");
    
      return Checkpoint.None;
    }

    return new Checkpoint(
      ReadInt64LittleEndian(bytes.AsSpan(4)),
      ReadInt64LittleEndian(bytes.AsSpan(12)));
  }

  public async ValueTask CommitCheckpointAsync(Checkpoint checkpoint, CancellationToken ct) {
    byte[] bytes = new byte[24];

    WriteUInt32LittleEndian(bytes, CheckpointMagic);
    WriteInt64LittleEndian(bytes.AsSpan(4), checkpoint.Epoch);
    WriteInt64LittleEndian(bytes.AsSpan(12), checkpoint.LocalSequence);
    WriteUInt32LittleEndian(bytes.AsSpan(20), Crc32.HashToUInt32(bytes.AsSpan(0, 20)));

    string temp = _checkpointPath + ".tmp";

    await using (var file = new FileStream(
      temp, FileMode.Create, FileAccess.Write, FileShare.None)) {
      await file.WriteAsync(bytes, ct).ConfigureAwait(false);
      file.Flush(flushToDisk: true);
    }

    File.Move(temp, _checkpointPath, overwrite: true);
  }
}
