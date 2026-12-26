using System.Globalization;
using System.Text.Json;
using TraderDashboard.Domain.Enums;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Configuration;
using TraderDashboard.Infrastructure.Exceptions;

namespace TraderDashboard.Infrastructure.Coinbase; 

public sealed class CoinbaseParser : JsonExchangeParser {

  protected override SequenceMark ReadSequence(JsonElement root) =>
    root.TryGetProperty("sequence_num", out var seq) ?
      SequenceMark.Scalar(seq.GetInt64()) : SequenceMark.None;

  protected override ExchangeMessage ParseCore(JsonElement root) {
    if (root.TryGetProperty("type", out var typeElement)) {
      
      var typeName = typeElement.GetString() 
        ?? throw new ProtocolException("Message type is null.");
      var type = ParseType(typeName);

      return type switch {
        CoinbaseResponseType.Error => ParseError(root),
        _ => throw new UnsupportedMessageException(typeName)
      };
    }

    return ParseUpdate(root);
  }
  

  private ExchangeMessage ParseUpdate(JsonElement root) {
    var channelName = GetString(root, "channel");
    var channel = ParseChannel(channelName);

    return channel switch {
      CoinbaseChannel.OrderBook => ParseOrderBook(root),
      CoinbaseChannel.Subscription => ParseSubscriptionMessage(root),
      CoinbaseChannel.Trades => ParseTrades(root),
      CoinbaseChannel.Heartbeat => ParseHeartbeat(root),
      _ => throw new UnsupportedMessageException(channelName)
    };
  }

  #region OrderBook methods

  private CoinbaseOrderBookMessage ParseOrderBook(JsonElement root) {
    var timestamp = GetDateTimeOffset(root, "timestamp");
    var sequence = GetLong(root, "sequence_num");

    List<CoinbaseOrderBookEvent> events = [];

    foreach (var evt in root.GetProperty("events").EnumerateArray())
      events.Add(ParseOrderBookEvents(evt));

    return new CoinbaseOrderBookMessage(
      timestamp,
      sequence,
      events
    );
  }

  private CoinbaseOrderBookEvent ParseOrderBookEvents(JsonElement evt) {
    var type = ParseEventType(GetString(evt, "type"));
    var productId = GetString(evt, "product_id");

    List<CoinbaseOrderBookUpdate> updates = [];

    foreach (var upd in evt.GetProperty("updates").EnumerateArray())
      updates.Add(ParseOrderbookUpdate(upd));

    return new CoinbaseOrderBookEvent(type, productId, updates);
  }

  private CoinbaseOrderBookUpdate ParseOrderbookUpdate(JsonElement update) {
    return new CoinbaseOrderBookUpdate(
      Side: ParseBookSide(GetString(update, "side")),
      Price: GetDecimal(update, "price_level"),
      EventTime: GetDateTimeOffset(update, "event_time"),
      Quantity: GetDecimal(update, "new_quantity")
    );
  }

  private static readonly Dictionary<string, BookSide> BookSideMap =
    new(StringComparer.OrdinalIgnoreCase) {
      ["BID"] = BookSide.Bid,
      ["ASK"] = BookSide.Ask
    };

  private static BookSide ParseBookSide(string value) =>
    ParseEnum(value, BookSideMap);

  #endregion


  #region Trade methods

  private CoinbaseTradeMessage ParseTrades(JsonElement root) {
    var timestamp = GetDateTimeOffset(root, "timestamp");
    var sequence = GetLong(root, "sequence_num");

    List<CoinbaseTradeEvent> events = [];
    foreach (var evt in root.GetProperty("events").EnumerateArray())
      events.Add(ParseTradeEvents(evt));

    return new CoinbaseTradeMessage(
      timestamp, 
      sequence, 
      events
    );
  }

  private CoinbaseTradeEvent ParseTradeEvents(JsonElement evt) {
    var type = ParseEventType(GetString(evt, "type"));

    List<CoinbaseTrade> trades = [];

    foreach (var trade in evt.GetProperty("trades").EnumerateArray())
      trades.Add(ParseTrade(trade));
    return new CoinbaseTradeEvent(type, trades);

  }

  private CoinbaseTrade ParseTrade(JsonElement trade) {
    return new CoinbaseTrade(
      TradeId: GetString(trade, "trade_id"),
      ProductId: GetString(trade, "product_id"),
      Price: GetDecimal(trade, "price"),
      Size: GetDecimal(trade, "size"),
      Side: ParseTradeSide(GetString(trade, "side")),
      Time: GetDateTimeOffset(trade, "time")
    );
  }

  private CoinbaseErrorMessage ParseError(JsonElement root) {
    return new CoinbaseErrorMessage(GetString(root, "message"));
  }

  private static readonly Dictionary<string, TradeSide> TradeSideMap =
    new(StringComparer.OrdinalIgnoreCase) {
      ["BUY"] = TradeSide.Buy,
      ["SELL"] = TradeSide.Sell
    };

  private static TradeSide ParseTradeSide(string value) =>
    ParseEnum(value, TradeSideMap);

  #endregion

  private CoinbaseSubscriptionMessage ParseSubscriptionMessage(JsonElement root) {
    var timestamp = GetDateTimeOffset(root, "timestamp");
    var sequence = GetLong(root, "sequence_num");

    List<CoinbaseSubscriptionEvent> events = [];

    foreach (var evt in root.GetProperty("events").EnumerateArray()) {
      Dictionary<string, IReadOnlyList<string>> subscriptions = [];

      foreach (var property in evt.GetProperty("subscriptions").EnumerateObject()) {
        List<string> values = [];

        foreach (var value in property.Value.EnumerateArray()) {
          values.Add(value.GetString() 
            ?? throw new ProtocolException($"Subscription value for {property.Name} is null."));
        }
        subscriptions[property.Name] = values;
      }
      events.Add(new (subscriptions));
    }

    return new(timestamp, sequence, events);
  }


  private CoinbaseHeartbeatMessage ParseHeartbeat(JsonElement root) {
    var timestamp = GetDateTimeOffset(root, "timestamp");
    var sequence = GetLong(root, "sequence_num");

    List<CoinbaseHeartbeatEvent> events = [];
    foreach (var evt in root.GetProperty("events").EnumerateArray()) {
      var currentTime = ParseCoinbaseCurrentMessage(GetString(evt, "current_time"));

      events.Add(new (currentTime, GetLong(evt, "heartbeat_counter")));
    }

    return new CoinbaseHeartbeatMessage(sequence, timestamp, events);
  }


  private static readonly Dictionary<string, CoinbaseEventType> EventTypeMap =
    new(StringComparer.OrdinalIgnoreCase) {
      ["UPDATE"] = CoinbaseEventType.Update,
      ["SNAPSHOT"] = CoinbaseEventType.Snapshot
    };

  private static CoinbaseEventType ParseEventType(string value) =>
    ParseEnum(value, EventTypeMap);

  private static readonly Dictionary<string, CoinbaseResponseType> ResponseTypeMap =
    new(StringComparer.OrdinalIgnoreCase) {
      ["SUBSCRIPTIONS"] = CoinbaseResponseType.Subscriptions,
      ["UPDATE"] = CoinbaseResponseType.Update,
      ["ERROR"] = CoinbaseResponseType.Error
    };

  private static CoinbaseResponseType ParseType(string value) =>
    ParseEnum(value, ResponseTypeMap);

  private static readonly Dictionary<string, CoinbaseChannel> ChannelMap =
    new(StringComparer.OrdinalIgnoreCase) {
      ["L2_DATA"] = CoinbaseChannel.OrderBook,
      ["MARKET_TRADES"] = CoinbaseChannel.Trades,
      ["HEARTBEATS"] = CoinbaseChannel.Heartbeat,
      ["SUBSCRIPTIONS"] = CoinbaseChannel.Subscription
    };

  private static CoinbaseChannel ParseChannel(string value) =>
    ParseEnum(value, ChannelMap);

  private static DateTimeOffset ParseCoinbaseCurrentMessage(string value) {
    var timestamp = value.Split(" m=", 2)[0];
    var dotIdx = timestamp.IndexOf('.');

    if (dotIdx >= 0) {
      var fractionEnd = timestamp.IndexOf(' ', dotIdx);
      var fraction = timestamp[(dotIdx + 1)..fractionEnd];

      if (fraction.Length > 7) {
        timestamp = timestamp[..(dotIdx + 1)] + fraction[..7] + timestamp[fractionEnd..];
      }
    }
    return DateTimeOffset.ParseExact(
      timestamp,
      "yyyy-MM-dd HH:mm:ss.fffffff +0000 'UTC'",
      CultureInfo.InvariantCulture,
      DateTimeStyles.AssumeUniversal
    );
  }
}


