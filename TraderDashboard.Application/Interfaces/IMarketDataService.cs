using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 


public interface IMarketDataService {

  Task HandleUpdateAsync(OrderBookUpdate update);
  Task StartAsync();
}
