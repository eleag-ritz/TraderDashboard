using System.Globalization;
using TraderDashboard.Domain.Exceptions;

namespace TraderDashboard.Domain.ValueObjects;


public sealed record Quantity : IComparable<Quantity> {
  
  public decimal Value { get; }

  public Quantity(decimal value) {
    if (value <= 0)
      throw new InvalidQuantityException(value);

    Value = value;
  }

  public int CompareTo(Quantity? other) {
    ArgumentNullException.ThrowIfNull(other);

    return Value.CompareTo(other.Value);
  }

  public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);

  public static Quantity operator +(Quantity left, Quantity right) {
    return new (left.Value + right.Value);
  }

  public static Quantity operator -(Quantity left, Quantity right) {
    return new(left.Value - right.Value);
  }

  public static bool operator >(Quantity left, Quantity right) 
    => left.CompareTo(right) > 0;
  

  public static bool operator <(Quantity left, Quantity right) 
    => left.CompareTo(right) < 0; 

}
