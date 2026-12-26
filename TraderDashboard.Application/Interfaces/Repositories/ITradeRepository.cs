using Npgsql;
using TraderDashboard.Application.DTOs;

namespace TraderDashboard.Application.Interfaces.Repositories;


public interface ITradeRepository {
  Task CopyBatchAsync(
    NpgsqlConnection connection,
    NpgsqlTransaction tx,
    IReadOnlyList<TradeRow> rows,
    CancellationToken ct
  );
}
