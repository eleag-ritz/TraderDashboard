using System.Collections.Concurrent;
using TraderDashboard.Application.Interfaces.Caches;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Infrastructure.Persistence;

public sealed class InstrumentCache : IInstrumentCache {
  private readonly ConcurrentDictionary<InstrumentKey, long> _instruments = new();

  public void Add(InstrumentKey instrumentKey, long instrumentId) {
    Console.WriteLine(
        $"InstrumentCache.Add: {instrumentKey} -> {instrumentId}");
    if (!_instruments.TryAdd(instrumentKey, instrumentId)) {
      throw new InvalidOperationException($"Instrument '{instrumentKey}' already exists.");
    }
  }

  public bool TryGet(InstrumentKey instrumentKey, out long instrumentId) {
    return _instruments.TryGetValue(instrumentKey, out instrumentId);
  }

  public void Load(IReadOnlyDictionary<InstrumentKey, long> mappings) {
    Console.WriteLine(
        $"InstrumentCache.Load: existing={_instruments.Count}, incoming={mappings.Count}");
    ArgumentNullException.ThrowIfNull(mappings);
    if (!_instruments.IsEmpty)
      throw new InvalidOperationException("Instrument cache has already been initialized.");

    foreach (var inst in mappings) {
      if (!_instruments.TryAdd(inst.Key, inst.Value)) {
        throw new InvalidOperationException($"Duplicate instrument: {inst.Key}");
      }
    }
  }
}
