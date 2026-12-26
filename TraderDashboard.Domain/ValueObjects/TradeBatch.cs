using TraderDashboard.Domain.Entities;

namespace TraderDashboard.Domain.ValueObjects;


public sealed record TradeBatch(
  Exchange Exchange,
  SequenceNumber SequenceNumber,
  IReadOnlyList<Trade> Trades
);
