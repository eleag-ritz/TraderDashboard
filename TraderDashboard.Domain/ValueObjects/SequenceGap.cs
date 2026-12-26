namespace TraderDashboard.Domain.ValueObjects; 

public sealed record SequenceGap(
  Guid CollectorId,
  long ConnectionEpoch,
  string Scope,
  long Expected,
  long Observed,
  DateTime ReceivedAtUtc);
