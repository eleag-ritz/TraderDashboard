namespace TraderDashboard.Domain.ValueObjects;


public sealed record Exchange(string Value);

public static class DomainExchanges {
  public static readonly Exchange Coinbase = new("Coinbase");
  public static readonly Exchange Binance = new("Binance");
}
