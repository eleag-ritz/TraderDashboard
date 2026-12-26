using TraderDashboard.Domain.Entities;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 


public interface IOrderBookManager {

  Orderbook GetOrCreate(InstrumentKey instrumentId);

  IReadOnlyCollection<Orderbook> GetAll();
}
