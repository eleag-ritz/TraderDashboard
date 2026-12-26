using Npgsql;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Configuration;

namespace TraderDashboard.Infrastructure.Repositories; 

public sealed class ExchangeRepository : IExchangeRepository {
  private readonly IDbConnectionFactory _connectionFactory;

  private const string GetExchangesSql = """
    SELECT id, name
    FROM exchanges;
  """;

  public ExchangeRepository(IDbConnectionFactory connectionFactory) {
    ArgumentNullException.ThrowIfNull(connectionFactory);

    _connectionFactory = connectionFactory;
  }

  public async Task<IReadOnlyDictionary<Exchange, long>> 
  GetMappingsAsync(CancellationToken ct) {
    await using var connection = await _connectionFactory.CreateAsync(ct);
    await using var command = new NpgsqlCommand(GetExchangesSql, connection);

    await using var reader = await command.ExecuteReaderAsync(ct);

    Dictionary<Exchange, long> exchanges = new();

    while (await reader.ReadAsync(ct)) {
      var id = reader.GetInt64(0);
      Exchange exchange = new(reader.GetString(1));

      exchanges.Add(exchange, id);
    }

    return exchanges;
  }


}
