using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Subscribe; 

public sealed record CoinbaseSubscribeLevel2Request(
  [property: JsonPropertyName("product_ids")]
  IReadOnlyList<string> ProductIds
) : CoinbaseSubscribeRequest {

  [JsonPropertyName("channel")]
  public string Channel => "level2";
}
