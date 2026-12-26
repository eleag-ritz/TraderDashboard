using System.Globalization;
using TraderDashboard.Domain.Exceptions;

namespace TraderDashboard.Domain.ValueObjects;


public sealed record TradeId {
  public string Value { get; }

  public TradeId(string value) {
    ArgumentNullException.ThrowIfNull(value);

    if (string.IsNullOrWhiteSpace(value))
      throw new InvalidTradeIdException();

    value = value.Trim();

    if (value.Length > 128)
      throw new InvalidTradeIdException();

    Value = value;
  }

  public override string ToString() => Value;
}
