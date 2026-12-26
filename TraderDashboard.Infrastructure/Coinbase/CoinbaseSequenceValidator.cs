using TraderDashboard.Domain.Enums;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Infrastructure.Coinbase;

public sealed class CoinbaseSequenceValidator {

  private readonly Dictionary<string, long> _lastEnd = new(StringComparer.Ordinal);

  public ContinuityResult Validate(in SequenceMark mark) {
    if (!mark.HasValue)
      return new ContinuityResult(ContinuityStatus.NotApplicable, "", 0, 0);

    if (!_lastEnd.TryGetValue(mark.Scope, out long lastEnd)) {
      _lastEnd[mark.Scope] = mark.End;
      return new ContinuityResult(ContinuityStatus.First, mark.Scope, 0, mark.Start);
    }

    long expected = lastEnd + 1;

    _lastEnd[mark.Scope] = mark.End;

    ContinuityStatus status = mark.Start == expected ? ContinuityStatus.Continuous
      : mark.Start > expected ? ContinuityStatus.Gap
      : ContinuityStatus.Duplicate;

    return new(status, mark.Scope, expected, mark.Start);
  }

  public void Reset() => _lastEnd.Clear();

  public void ResetScope(string scope) => _lastEnd.Remove(scope);
}
