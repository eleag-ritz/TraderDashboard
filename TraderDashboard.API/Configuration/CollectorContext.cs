using TraderDashboard.Application.Interfaces;

namespace TraderDashboard.Infrastructure.Configuration;


public sealed class CollectorContext : ICollectorContext {

  private Guid _collectorId;
  private bool _initialized;

  public Guid CollectorId {
    get {
      if (!_initialized)
        throw new InvalidOperationException("Collector context has not been initialized.");
      return _collectorId;
    }
  }

  public void Initialize(Guid collectorId) {
    if (collectorId == Guid.Empty) 
      throw new ArgumentException("Collector ID cannot be empty.", nameof(collectorId));

    if (_initialized) 
      throw new InvalidOperationException("Collector context has already been initialized.");

    _collectorId = collectorId;
    _initialized = true;
  }
}
