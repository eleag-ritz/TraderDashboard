using Microsoft.Extensions.Options;
using Npgsql;

namespace TraderDashboard.Infrastructure.Configuration;

public sealed class NpgsqlConnectionFactory : IDbConnectionFactory {
  private readonly NpgsqlDataSource _dataSource;

  public NpgsqlConnectionFactory(NpgsqlDataSource dataSource) {
    ArgumentNullException.ThrowIfNull(dataSource);
    _dataSource = dataSource;
  }

  public ValueTask<NpgsqlConnection> CreateAsync(CancellationToken ct = default) {
    return _dataSource.OpenConnectionAsync(ct);
  }
}
