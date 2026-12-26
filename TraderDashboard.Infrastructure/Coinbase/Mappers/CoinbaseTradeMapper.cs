using TraderDashboard.Domain.Entities;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Interfaces;
using TraderDashboard.Infrastructure.Coinbase.Protocol;
namespace TraderDashboard.Infrastructure.Coinbase.Mappers;


public class CoinbaseTradeMapper: IMessageMapper<CoinbaseTradeMessage, TradeBatch> {

  public TradeBatch Map(CoinbaseTradeMessage tradeMessage) {

    var tradesSize = tradeMessage.Events.Sum(e => e.Trades.Count);
    List<Trade> trades = new List<Trade>(tradesSize);

    foreach (var evt in tradeMessage.Events) {
      foreach (CoinbaseTrade t in evt.Trades) {

        TradeId tradeId = new(t.TradeId);
        Symbol symbol = new(t.ProductId);

        trades.Add(new Trade(
          tradeId: tradeId,
          symbol: symbol,
          price: new Price(t.Price),
          quantity: new Quantity(t.Size),
          side: t.Side,
          timestamp: t.Time
        ));
      }
    }
    SequenceNumber sequenceNumber = new(tradeMessage.SequenceNumber);
    return new TradeBatch(
      Exchange: DomainExchanges.Coinbase,
      SequenceNumber: sequenceNumber,
      Trades:trades
    );
  }
  
}
