using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces.Repositories; 


public interface IInstrumentRepository {
  Task<long> GetIdAsync(InstrumentKey instrumentKey, CancellationToken ct);

  Task<IReadOnlyDictionary<InstrumentKey, long>> 
    GetMappingsAsync(CancellationToken ct);
}
