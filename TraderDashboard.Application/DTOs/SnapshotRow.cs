namespace TraderDashboard.Application.DTOs; 

public sealed record SnapshotRow {
  public required Guid Id { get; init; }
  public required long InstrumentId { get; init; }
  public required Guid CollectorId { get; init; }
  public required string ShardId { get; init; }
  public required long ConnectionEpoch { get; init; }
  public required long SequenceNumber { get; init; }
  public required DateTimeOffset ExchangeTimestamp { get; init; }
  public required IReadOnlyList<SnapshotLevelRow> Levels { get; init; }
}
