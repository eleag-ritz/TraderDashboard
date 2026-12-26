using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Subscribe;

public sealed record CoinbaseSubscribeTradesRequest(
  [property: JsonPropertyName("product_ids")]
  IReadOnlyList<string> ProductIds
) : CoinbaseSubscribeRequest {

  [JsonPropertyName("channel")]
  public string Channel => "market_trades";
}