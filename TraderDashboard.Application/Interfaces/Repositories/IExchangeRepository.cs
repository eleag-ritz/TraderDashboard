using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces.Repositories; 

public interface IExchangeRepository {

  Task<IReadOnlyDictionary<Exchange, long>>
    GetMappingsAsync(CancellationToken ct);

}
