using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Interfaces;

namespace TraderDashboard.Infrastructure.Coinbase.Mappers;


public class CoinbaseOrderBookMapper : 
  IMessageMapper<CoinbaseOrderBookMessage, OrderBookUpdateBatch> {
  
  public OrderBookUpdateBatch Map(CoinbaseOrderBookMessage bookMessage) {
    List<OrderbookSnapshot> snapshots = [];
    List<OrderBookUpdate> updates = [];
    
    var sequence = new SequenceNumber(bookMessage.SequenceNumber);
    
    foreach (CoinbaseOrderBookEvent evt in bookMessage.Events) {
      var symbol = new Symbol(evt.ProductId);

      if (evt.Type is CoinbaseEventType.Snapshot) {
        List<OrderbookLevel> levels = new (evt.Updates.Count);

        foreach (CoinbaseOrderBookUpdate level in evt.Updates) {
          PriceLevel priceLevel = MapPriceLevel(level.Price, level.Quantity);
          levels.Add(new OrderbookLevel(level.Side, priceLevel));
        }

        snapshots.Add(new OrderbookSnapshot(symbol, levels));
        continue;
      }

      foreach (CoinbaseOrderBookUpdate update in evt.Updates) {
        updates.Add(update.Quantity == 0m ?
          new RemoveOrderBookUpdate(
            symbol,
            update.Side,
            new Price(update.Price),
            sequence,
            update.EventTime) :
          new UpsertOrderBookUpdate(symbol, update.Side, 
            MapPriceLevel(update.Price, update.Quantity),
            sequence,
            update.EventTime));
      }
    }

    return new OrderBookUpdateBatch(
      Exchange: DomainExchanges.Coinbase,
      SequenceNumber: sequence,
      Timestamp: bookMessage.Timestamp,
      Updates: updates,
      Snapshots: snapshots
    );
  }

  private static PriceLevel MapPriceLevel(decimal price, decimal quantity) {
    return new(new Price(price), new Quantity(quantity));
  }
}
