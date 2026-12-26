using System.Globalization;
using TraderDashboard.Domain.Exceptions;

namespace TraderDashboard.Domain.ValueObjects;


public sealed record Symbol {
  public string Value { get; }

  public Symbol(string value) {
    if (string.IsNullOrWhiteSpace(value))
      throw new InvalidSymbolException();

    value = value.Trim().ToUpperInvariant();

    if (value.Length > 32)
      throw new InvalidSymbolException();

    Value = value;
  }

  public override string ToString() => Value;
}
