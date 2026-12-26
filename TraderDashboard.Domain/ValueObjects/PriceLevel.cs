namespace TraderDashboard.Domain.ValueObjects;


public sealed record PriceLevel {
  public Price Price { get; }
  public Quantity Quantity { get; }

  public PriceLevel(Price price, Quantity quantity) {
    ArgumentNullException.ThrowIfNull(price);
    ArgumentNullException.ThrowIfNull(quantity);

    Price = price;
    Quantity = quantity;
  }

  public decimal Notional => Price.Value * Quantity.Value;
}
