using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Unsubscribe;

public sealed record CoinbaseUnsubscribeTradesRequest(
  IReadOnlyList<string> ProductIds
) : CoinbaseUnsubscribeRequest {
  [JsonPropertyName("channel")]
  public string Channel => "market_trades";
}