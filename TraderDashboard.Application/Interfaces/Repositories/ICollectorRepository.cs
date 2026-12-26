using TraderDashboard.Domain.Entities;
using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Application.Interfaces.Repositories;


public interface ICollectorRepository {
  Task RegisterAsync(Collector collector, CancellationToken ct);

  Task UpdateStatusAsync(
    Guid collectorId,
    CollectorStatus newStatus,
    CancellationToken ct
  );

  Task MarkStoppedAsync(
    Guid collectorId,
    CollectorStatus finalStatus,
    CancellationToken ct
  );
}
