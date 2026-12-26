namespace TraderDashboard.Infrastructure.Configuration; 

public sealed class BatchProcessorOptions {

  public const string SectionName = "BatchProcessor";

  public int BatchSize { get; init; } = 500;

  public TimeSpan FlushInterval { get; init; } = TimeSpan.FromMilliseconds(1000);
}
