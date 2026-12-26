using TraderDashboard.Domain.Enums;
using TraderDashboard.Domain.Exceptions;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Domain.Entities;


public sealed class Orderbook: BaseEntity<InstrumentKey> {

  private readonly SortedDictionary<Price, PriceLevel> _bids;
  private readonly SortedDictionary<Price, PriceLevel> _asks;

  public SequenceNumber SequenceNumber { get; private set; }
  public DateTimeOffset LastUpdated { get; private set; }


  public Orderbook(
    InstrumentKey instrumentId, 
    SequenceNumber sequenceNumber
  ) : base(instrumentId) {

    ArgumentNullException.ThrowIfNull(sequenceNumber);
    
    SequenceNumber = sequenceNumber;
    LastUpdated = DateTimeOffset.UtcNow;
    
    _asks = new SortedDictionary<Price, PriceLevel>();
    _bids = new SortedDictionary<Price, PriceLevel>(
      Comparer<Price>.Create((a,b) => b.CompareTo(a)));
  }

  public IReadOnlyCollection<PriceLevel> Bids => _bids.Values;
  public IReadOnlyCollection<PriceLevel> Asks => _asks.Values;

  public PriceLevel? BestBid => _bids.Count == 0 ? null : _bids.First().Value;
  public PriceLevel? BestAsk => _asks.Count == 0 ? null : _asks.First().Value;

  public Price? MidPrice {
    get {
      if (BestBid is null || BestAsk is null)
        return null;
      return (BestBid.Price + BestAsk.Price) / 2;
    }
  }

  public Price? Spread {
    get {
      if (BestBid is null || BestAsk is null)
        return null;
      return BestAsk.Price - BestBid.Price;
    }
  }

  public void Apply(OrderBookUpdate update) {
    ArgumentNullException.ThrowIfNull(update);
    ValidateUpdate(update);
    switch(update) {
      case UpsertOrderBookUpdate upsert:
        ApplyUpsert(upsert);
        break;
      case RemoveOrderBookUpdate remove:
        ApplyRemove(remove);
        break;
      default:
        throw new UnsupportedOrderBookUpdateException(update.GetType().Name);
    }

    SequenceNumber = update.SequenceNumber;
    LastUpdated = update.Timestamp;
  }
  
  private void ApplyUpsert(UpsertOrderBookUpdate upsert) {
    if (upsert.Side == BookSide.Bid) {
      UpsertBid(upsert);
    }
    else {
      UpsertAsk(upsert);
    }
  }

  private void ApplyRemove(RemoveOrderBookUpdate remove) {
    if (remove.Side == BookSide.Bid) {
      RemoveBid(remove.Price);
    }
    else {
      RemoveAsk(remove.Price);
    }
  }

  private void UpsertBid(UpsertOrderBookUpdate update) {
    _bids[update.PriceLevel.Price] = update.PriceLevel;
  }

  private void UpsertAsk(UpsertOrderBookUpdate update) {
    _asks[update.PriceLevel.Price] = update.PriceLevel;
  }

  private void RemoveBid(Price price) {
    _bids.Remove(price);
  }

  private void RemoveAsk(Price price) {
    _asks.Remove(price);
  }

  private void ValidateUpdate(OrderBookUpdate update) {
    if (update.SequenceNumber <= SequenceNumber)
      throw new InvalidSequenceNumberException(update.SequenceNumber.Value);
    if (update.SequenceNumber > SequenceNumber + 1)
      throw new SequenceGapException(SequenceNumber.Value, update.SequenceNumber.Value);
    if (update.Timestamp < LastUpdated)
      throw new InvalidOrderBookUpdateException("Invalid update for the current state of this order book");
  }

  public void Clear() {
    _bids.Clear();
    _asks.Clear();
  }
}
