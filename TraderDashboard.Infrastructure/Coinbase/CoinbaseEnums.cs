namespace TraderDashboard.Infrastructure.Coinbase;


public enum CoinbaseChannel {
  OrderBook,
  Trades,
  Heartbeat,
  Subscription
}

public enum CoinbaseEventType {
  Snapshot,
  Update
}

public enum CoinbaseResponseType {
  Subscriptions,
  Update,
  Error
}

