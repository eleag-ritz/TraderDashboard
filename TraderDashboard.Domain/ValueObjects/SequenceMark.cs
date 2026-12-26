namespace TraderDashboard.Domain.ValueObjects; 

public readonly record struct SequenceMark(long Start, long End, string Scope) {

  public static readonly SequenceMark None = new(-1, -1, "");

  public bool HasValue => Start >= 0;

  public bool IsConnectionWide => Scope.Length == 0;

  public static SequenceMark Scalar(long value, string scope = "") =>
    new(value, value, scope);
}

