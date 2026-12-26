using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Subscribe; 

public sealed record CoinbaseSubscribeHeartbeatRequest : CoinbaseSubscribeRequest {
  [JsonPropertyName("channel")]
  public string Channel => "heartbeats";
}
