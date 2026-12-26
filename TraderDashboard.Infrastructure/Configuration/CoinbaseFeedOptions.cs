using TraderDashboard.Infrastructure.Coinbase;

namespace TraderDashboard.Infrastructure.Configuration; 


public sealed class CoinbaseFeedOptions {

  public const string SectionName = "CoinbaseExchangeFeed";

  public required IReadOnlyList<string> Products { get; init; }
  public required IReadOnlyList<CoinbaseChannel> Channels { get; init; }

  public TimeSpan ReconnectDelay { get; init; } = TimeSpan.FromSeconds(2);

  public TimeSpan HeartbeatTimeout { get; init; } = TimeSpan.FromSeconds(10);
  public TimeSpan HeartbeatCheckInterval { get; init; } = TimeSpan.FromSeconds(5);

}
