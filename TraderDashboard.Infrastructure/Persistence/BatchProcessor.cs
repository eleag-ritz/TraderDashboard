using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Channels;
using TraderDashboard.Application.Interfaces;
using TraderDashboard.Infrastructure.Configuration;
using TraderDashboard.Infrastructure.Exceptions;

namespace TraderDashboard.Infrastructure.Persistence;


public sealed class BatchProcessor<T> : BackgroundService, IBatchSink<T> {

  private readonly Channel<T> _channel;

  private readonly ILogger<BatchProcessor<T>> _logger;
  private readonly BatchProcessorOptions _options;

  private readonly Func<IReadOnlyList<T>, CancellationToken, Task> _persist;

  public BatchProcessor(
    Func<IReadOnlyList<T>, CancellationToken, Task> persist,
    IOptions<BatchProcessorOptions> options,
    ILogger<BatchProcessor<T>> logger
  ) {
    ArgumentNullException.ThrowIfNull(options);
    ArgumentNullException.ThrowIfNull(logger);

    _options = options.Value;
    if (_options.BatchSize <= 0)
      throw new BatchProcessorException("Batch size cannot be less than 0.");

    if (_options.FlushInterval <= TimeSpan.Zero)
      throw new BatchProcessorException("Flush interval cannot be less than 0.");

    _channel = Channel.CreateBounded<T>(
      new BoundedChannelOptions(50_000) {
        SingleReader = true,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
      }
    );

    _persist = persist;
    _logger = logger;
  }

  private async Task ProcessAsync(CancellationToken ct) {
    var reader = _channel.Reader;
    var batch = new List<T>(_options.BatchSize);

    var delayTask = Task.Delay(_options.FlushInterval, ct);
    var readTask = reader.WaitToReadAsync(ct).AsTask();

    while (!ct.IsCancellationRequested) {
      var completed = await Task.WhenAny(delayTask, readTask);
      if (completed == delayTask) {
        await FlushAsync(batch, ct);

        delayTask = Task.Delay(_options.FlushInterval, ct);
      }
      if (completed == readTask) {
        if (!await readTask) break;
        while (reader.TryRead(out var item)) {
          batch.Add(item);

          if (batch.Count >= _options.BatchSize) {
            await FlushAsync(batch, ct);
            delayTask = Task.Delay(_options.FlushInterval, ct);
          }
        }
        readTask = reader.WaitToReadAsync(ct).AsTask();
      }
    }

    await FlushAsync(batch, ct);
  }

  private async Task FlushAsync(List<T> batch, CancellationToken ct) {
    if (batch.Count == 0) return;
    try {
      await _persist(batch, ct);
    }
    catch (Exception ex) {
      _logger.LogError(ex, "Database COPY failed.");
      throw;
    }

    batch.Clear();
  }

  public ValueTask PublishAsync(T item, CancellationToken ct) {
    return _channel.Writer.WriteAsync(item, ct);
  }

  protected override Task ExecuteAsync(CancellationToken stoppingToken) {
    return ProcessAsync(stoppingToken);
  }

}