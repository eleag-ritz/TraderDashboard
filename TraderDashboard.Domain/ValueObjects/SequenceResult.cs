using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Domain.ValueObjects; 

public sealed record SequenceResult(
  SequenceStatus Status,
  long Received,
  long? Expected
);
