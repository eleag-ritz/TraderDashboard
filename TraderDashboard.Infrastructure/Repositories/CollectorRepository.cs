using Npgsql;
using NpgsqlTypes;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.Entities;
using TraderDashboard.Domain.Enums;
using TraderDashboard.Infrastructure.Configuration;
using TraderDashboard.Infrastructure.Exceptions;

namespace TraderDashboard.Infrastructure.Repositories; 


public sealed class CollectorRepository: ICollectorRepository {
  private readonly IDbConnectionFactory _connectionFactory;

  private const string RegisterCollectorSql = """
    INSERT INTO collectors (
      id,
      hostname,
      version,
      started_at,
      status
    )
    VALUES (
      @Id,
      @Hostname,
      @Version,
      @StartedAt,
      @Status
    );
  """;

  private const string UpdateCollectorSql = """
    UPDATE collectors
    SET status = @Status
    WHERE id = @Id;
  """;

  private const string StopCollectorSql = """
    UPDATE collectors
    SET 
      status = @Status,
      stopped_at = NOW()
    WHERE id = @Id;
  """;

  public CollectorRepository(IDbConnectionFactory connectionFactory) {
    ArgumentNullException.ThrowIfNull(connectionFactory);
    _connectionFactory = connectionFactory;
  }

  public async Task RegisterAsync(Collector collector, CancellationToken ct) {
    await using var connection = await _connectionFactory.CreateAsync(ct);
    await using var command = new NpgsqlCommand(RegisterCollectorSql, connection);

    command.Parameters.Add(
      new NpgsqlParameter("Id", NpgsqlDbType.Uuid) { Value = collector.Id });

    command.Parameters.Add(
      new NpgsqlParameter<string>("Hostname", collector.Hostname));

    command.Parameters.Add(
      new NpgsqlParameter<string>("Version", collector.Version));

    command.Parameters.Add(
      new NpgsqlParameter("StartedAt", NpgsqlDbType.TimestampTz) { Value = collector.StartedAt });

    command.Parameters.Add(
      new NpgsqlParameter("Status", NpgsqlDbType.Smallint) { Value = (short)collector.Status });

    var rows = await command.ExecuteNonQueryAsync(ct);

    if (rows != 1) 
      throw new DatabaseQueryException($"Expected to insert one collector, inserted {rows}.");
  }

  public async Task UpdateStatusAsync(
    Guid collectorId,
    CollectorStatus newStatus,
    CancellationToken ct
  ) {
    await using var connection = await _connectionFactory.CreateAsync(ct);
    await using var command = new NpgsqlCommand(UpdateCollectorSql, connection);

    command.Parameters.Add(
      new NpgsqlParameter("Status", NpgsqlDbType.Smallint) { Value = (short)newStatus });

    command.Parameters.Add(
      new NpgsqlParameter("Id", NpgsqlDbType.Uuid) { Value = collectorId });

    var rows = await command.ExecuteNonQueryAsync(ct);

    if (rows != 1)
      throw new DatabaseQueryException($"Expected to update one collector, updated {rows}.");
  }

  public async Task MarkStoppedAsync(
    Guid collectorId,
    CollectorStatus finalStatus,
    CancellationToken ct
  ) {
    if (finalStatus is not CollectorStatus.Stopped
    && finalStatus is not CollectorStatus.Faulted) {
      throw new ArgumentException();
    }
    await using var connection = await _connectionFactory.CreateAsync(ct);
    await using var command = new NpgsqlCommand(StopCollectorSql, connection);

    command.Parameters.Add(
      new NpgsqlParameter("Status", NpgsqlDbType.Smallint) { Value = (short)finalStatus });

    command.Parameters.Add(
      new NpgsqlParameter("Id", NpgsqlDbType.Uuid) { Value = collectorId });

    var rows = await command.ExecuteNonQueryAsync(ct);

    if (rows != 1)
      throw new DatabaseQueryException($"Expected to mark stopped one collector, updated {rows}.");
  }

}
