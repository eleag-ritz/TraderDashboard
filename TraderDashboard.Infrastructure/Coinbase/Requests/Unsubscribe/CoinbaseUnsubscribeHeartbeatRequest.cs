using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Unsubscribe;

public sealed record CoinbaseUnsubscribeHeartbeatRequest : CoinbaseUnsubscribeRequest {
  [JsonPropertyName("channel")]
  public string Channel => "heartbeats";
}
