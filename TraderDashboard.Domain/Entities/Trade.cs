using TraderDashboard.Domain.Enums;
using TraderDashboard.Domain.Exceptions;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Domain.Entities;


public sealed class Trade : BaseEntity<TradeId> {
  public Symbol Symbol { get; }
  public Price Price { get; }
  public Quantity Quantity { get; }
  public TradeSide Side { get; }
  public DateTimeOffset Timestamp { get; }

  public Trade(
    TradeId tradeId,
    Symbol symbol,
    Price price,
    Quantity quantity,
    TradeSide side,
    DateTimeOffset timestamp
  ) : base(tradeId) {
    ArgumentNullException.ThrowIfNull(symbol);
    ArgumentNullException.ThrowIfNull(price);
    ArgumentNullException.ThrowIfNull(quantity);

    if (timestamp == default)
      throw new InvalidTradeException("Timestamp cannot be the default value.");
    Symbol = symbol;
    Price = price;
    Quantity = quantity;
    Side = side;
    Timestamp = timestamp;
  }

}
