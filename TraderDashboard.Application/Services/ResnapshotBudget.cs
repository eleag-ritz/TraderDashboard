using Microsoft.Extensions.Logging;

namespace TraderDashboard.Application.Services; 

public sealed class ResnapshotBudget {
  private readonly int _capacity;
  private readonly TimeSpan _refillInterval;
  private readonly TimeProvider _time;

  private double _tokens;
  private long _lastRefillStamp;

  public ResnapshotBudget(
    int capacity = 3,
    TimeSpan? refillInterval = null,
    TimeProvider? time = null) {
    _capacity = capacity;
    _refillInterval = refillInterval ?? TimeSpan.FromMinutes(2);
    _time = time ?? TimeProvider.System;
    _tokens = capacity;
    _lastRefillStamp = _time.GetTimestamp();
  }

  public bool TryConsume() {
    Refill();

    if (_tokens < 1) return false;

    _tokens -= 1;
    return true;
  }

  private void Refill() {
    long now = _time.GetTimestamp();
    TimeSpan elapsed = _time.GetElapsedTime(_lastRefillStamp, now);
    _lastRefillStamp = now;

    _tokens = Math.Min(_capacity, _tokens + elapsed / _refillInterval);
  }
}

public sealed class BookValidityTracker {
  private readonly HashSet<string> _invalid = new(StringComparer.Ordinal);
  private readonly ILogger<BookValidityTracker> _logger;

  public BookValidityTracker(ILogger<BookValidityTracker> logger) => _logger = logger;  

  public bool IsInvalid(string productId) => _invalid.Contains(productId);

  public void Invalidate(string productId) {
    if (_invalid.Add(productId))
      _logger.LogWarning("Book state for {Product} invalidated; awaiting snapshot.",
        productId);
  }

  public void InvalidateAll(IEnumerable<string> productIds) {
    foreach (string product in productIds)
      _invalid.Add(product);

    _logger.LogWarning("Connection-wide gap: all {Count} book(s) invalidated.", 
      _invalid.Count);
  }

  public void MarkValid(string productId) {
    if (_invalid.Remove(productId))
      _logger.LogInformation("Book state for {Product} restored from snapshot.", productId);
  }
}
