using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Subscribe;

public abstract record CoinbaseSubscribeRequest {
  [JsonPropertyName("type")]
  public string Type => "subscribe";
}
