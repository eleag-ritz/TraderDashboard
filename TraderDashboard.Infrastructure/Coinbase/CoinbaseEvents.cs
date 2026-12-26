using TraderDashboard.Domain.Enums;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Infrastructure.Coinbase;

public abstract record CoinbaseEvent : ExchangeMessage;


public sealed record CoinbaseOrderBookEvent(
  CoinbaseEventType Type,
  string ProductId,
  IReadOnlyList<CoinbaseOrderBookUpdate> Updates
);

public sealed record CoinbaseOrderBookUpdate(
  BookSide Side,
  decimal Price,
  decimal Quantity,
  DateTimeOffset EventTime
);


public sealed record CoinbaseTradeEvent(
  CoinbaseEventType Type,
  IReadOnlyList<CoinbaseTrade> Trades
);

public sealed record CoinbaseTrade(
  string TradeId,
  string ProductId,
  decimal Price,
  decimal Size,
  TradeSide Side,
  DateTimeOffset Time
);


public sealed record CoinbaseSubscriptionEvent(
  IReadOnlyDictionary<string, IReadOnlyList<string>> Subscriptions
);

public sealed record CoinbaseSubscription(string Name, IReadOnlyList<string> Values);


public sealed record CoinbaseHeartbeatEvent(DateTimeOffset CurrentTime, long Counter);