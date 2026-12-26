using Npgsql;

namespace TraderDashboard.Infrastructure.Configuration;


public interface IDbConnectionFactory {
  ValueTask<NpgsqlConnection> CreateAsync(CancellationToken ct = default);
}
