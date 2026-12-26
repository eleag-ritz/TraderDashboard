namespace TraderDashboard.Domain.ValueObjects; 

public sealed record WalEntry(
  Guid EntryId,
  Exchange Exchange,
  Guid ConnectionId,
  DateTimeOffset ReceivedAt,
  ReadOnlyMemory<byte> Payload
);
