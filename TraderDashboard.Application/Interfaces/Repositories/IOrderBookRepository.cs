using Npgsql;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Domain.Entities;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces.Repositories; 

public interface IOrderBookRepository {

  Task CopyBatchAsync(
    NpgsqlConnection connection,
    NpgsqlTransaction tx,
    IReadOnlyList<OrderbookRow> updates,
    CancellationToken ct);

  Task<Orderbook?> GetByInstrumentAsync(
    InstrumentKey instrumentId,
    CancellationToken cancellationToken = default
  );

  Task SaveAsync(
    Orderbook orderbook,
    CancellationToken cancellationToken = default
  );
}
