using System.Collections.Frozen;
using TraderDashboard.Application.Interfaces.Caches;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Exceptions;

namespace TraderDashboard.Infrastructure.Persistence; 

public sealed class ExchangeCache : IExchangeCache {

  private FrozenDictionary<Exchange,long> _exchangeIds = FrozenDictionary<Exchange,long>.Empty;

  public void Load(IReadOnlyDictionary<Exchange, long> mappings) {
    if (_exchangeIds.Count != 0)
      throw new InvalidOperationException();

    _exchangeIds = mappings.ToFrozenDictionary();
  }

  public long GetId(Exchange exchange) {
    if (_exchangeIds.TryGetValue(exchange, out var id))
      return id;
    throw new ExchangeNotFoundException($"Exchange: '{exchange.Value}' not found");
  }

}
