using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces.Caches; 

public interface IInstrumentCache {

  bool TryGet(InstrumentKey instrumentKey, out long instrumentId);

  void Add(InstrumentKey instrumentKey, long instrumentId);

  void Load(IReadOnlyDictionary<InstrumentKey, long> mappings);
}
