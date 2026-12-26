using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Unsubscribe;

public sealed record CoinbaseUnsubscribeLevel2Request(
  IReadOnlyList<string> ProductIds
) : CoinbaseUnsubscribeRequest {
  [JsonPropertyName("channel")]
  public string Channel => "l2_data";
}
