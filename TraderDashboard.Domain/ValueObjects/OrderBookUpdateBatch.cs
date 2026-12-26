namespace TraderDashboard.Domain.ValueObjects; 


public sealed record OrderBookUpdateBatch(
  Exchange Exchange,
  SequenceNumber SequenceNumber,
  DateTimeOffset Timestamp,
  IReadOnlyList<OrderBookUpdate> Updates,
  IReadOnlyList<OrderbookSnapshot> Snapshots
 );
