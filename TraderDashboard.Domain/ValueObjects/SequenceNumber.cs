using System.Globalization;
using TraderDashboard.Domain.Exceptions;

namespace TraderDashboard.Domain.ValueObjects;

public sealed record SequenceNumber: IComparable<SequenceNumber> {
  public long Value { get; }

  public SequenceNumber(long value) {
    if (value < 0)
      throw new InvalidSequenceNumberException(value);

    Value = value;
  }

  public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);

  public int CompareTo(SequenceNumber? other) {
    ArgumentNullException.ThrowIfNull(other);

    return Value.CompareTo(other.Value);
  }

  public static bool operator >(SequenceNumber left, SequenceNumber right)
    => left.CompareTo(right) > 0;

  public static bool operator <(SequenceNumber left, SequenceNumber right)
    => left.CompareTo(right) < 0;

  public static bool operator >=(SequenceNumber left, SequenceNumber right)
    => left.CompareTo(right) >= 0;

  public static bool operator <=(SequenceNumber left, SequenceNumber right)
    => left.CompareTo(right) <= 0;

  public static SequenceNumber operator +(SequenceNumber left, long right) {
    return new SequenceNumber(left.Value + right);
  }
}
