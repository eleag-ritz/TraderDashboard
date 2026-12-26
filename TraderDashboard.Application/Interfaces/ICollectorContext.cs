namespace TraderDashboard.Application.Interfaces; 

public interface ICollectorContext {

  Guid CollectorId { get; }

  void Initialize(Guid collectorId);
}
