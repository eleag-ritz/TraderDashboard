using System.Globalization;
using TraderDashboard.Domain.Exceptions;

namespace TraderDashboard.Domain.ValueObjects;


public sealed record Price: IComparable<Price> {
  public decimal Value { get; }

  public Price(decimal value) {
    if (value <= 0)
      throw new InvalidPriceException(value);
    Value = value;
  }

  public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
  
  public int CompareTo(Price? other) {
    ArgumentNullException.ThrowIfNull(other);

    return Value.CompareTo(other.Value);
  }

  public static Price operator +(Price left, Price right) {
    return new(left.Value + right.Value);
  }

  public static Price operator -(Price left, Price right) {
    return new(left.Value - right.Value);
  }

  public static Price operator /(Price left, decimal right) {
    return new(left.Value / right);
  }

  public static bool operator >(Price left, Price right)
    => left.CompareTo(right) > 0;

  public static bool operator <(Price left, Price right)
    => left.CompareTo(right) < 0;

  public static bool operator >=(Price left, Price right)
    => left.CompareTo(right) >= 0;

  public static bool operator <=(Price left, Price right)
    => left.CompareTo(right) <= 0;
}
