using System.Text.Json.Serialization;

namespace TraderDashboard.Infrastructure.Coinbase.Requests.Unsubscribe; 

  
public abstract record CoinbaseUnsubscribeRequest {
  [JsonPropertyName("type")]
  public string Type => "unsubscribe";
}
