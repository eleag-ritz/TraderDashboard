using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces.Caches; 

public interface IExchangeCache {
  void Load(IReadOnlyDictionary<Exchange, long> mappings);

  long GetId(Exchange exchange);
}
