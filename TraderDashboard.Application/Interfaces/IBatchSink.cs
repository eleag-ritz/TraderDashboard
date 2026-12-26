using TraderDashboard.Application.DTOs;

namespace TraderDashboard.Application.Interfaces; 

public interface IBatchSink<T> {
  ValueTask PublishAsync(T item, CancellationToken ct);
}
