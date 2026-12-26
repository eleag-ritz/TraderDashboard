using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Domain.ValueObjects;


public abstract record OrderBookUpdate(
  Symbol Symbol,
  BookSide Side, 
  SequenceNumber SequenceNumber,
  DateTimeOffset Timestamp  
);


public sealed record UpsertOrderBookUpdate(
  Symbol Symbol,
  BookSide Side,
  PriceLevel PriceLevel,
  SequenceNumber SequenceNumber,
  DateTimeOffset Timestamp
) : OrderBookUpdate(Symbol, Side, SequenceNumber, Timestamp);


public sealed record RemoveOrderBookUpdate(
  Symbol Symbol,
  BookSide Side,
  Price Price,
  SequenceNumber SequenceNumber,
  DateTimeOffset Timestamp
) : OrderBookUpdate(Symbol, Side, SequenceNumber, Timestamp);

