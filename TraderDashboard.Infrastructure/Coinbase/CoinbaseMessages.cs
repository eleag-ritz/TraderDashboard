using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Infrastructure.Coinbase;

public sealed record CoinbaseTradeMessage(
  DateTimeOffset Timestamp,
  long SequenceNumber,
  IReadOnlyList<CoinbaseTradeEvent> Events
) : ExchangeMessage;


public sealed record CoinbaseSubscriptionMessage(
  DateTimeOffset Timestamp,
  long SequenceNumber,
  IReadOnlyCollection<CoinbaseSubscriptionEvent> Events
) : ExchangeMessage;


public sealed record CoinbaseOrderBookMessage(
  DateTimeOffset Timestamp,
  long SequenceNumber,
  IReadOnlyList<CoinbaseOrderBookEvent> Events
) : ExchangeMessage;


public sealed record CoinbaseHeartbeatMessage(
  long SequenceNumber,
  DateTimeOffset Timestamp,
  IReadOnlyCollection<CoinbaseHeartbeatEvent> events
) : ExchangeMessage;


public sealed record CoinbaseErrorMessage(string message) : ExchangeMessage;

public abstract record CoinbaseMessage(long SequenceNumber, DateTimeOffset Timestamp);