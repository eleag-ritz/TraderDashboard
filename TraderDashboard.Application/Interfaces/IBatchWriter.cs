namespace TraderDashboard.Application.Interfaces;


public interface IBatchWriter<T> {
  ValueTask EnqueueAsync(T item, CancellationToken ct = default);
}
