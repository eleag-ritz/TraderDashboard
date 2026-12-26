using Npgsql;
using NpgsqlTypes;
using TraderDashboard.Application.Interfaces.Caches;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Configuration;
using TraderDashboard.Infrastructure.Exceptions;

namespace TraderDashboard.Infrastructure.Repositories; 

public sealed class InstrumentRepository: IInstrumentRepository {

  private IDbConnectionFactory _connectionFactory { get; }

  private readonly IInstrumentCache _instrumentCache;

  public InstrumentRepository(
    IDbConnectionFactory connectionFactory,
    IInstrumentCache instrumentCache
  ) {
    _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    _instrumentCache = instrumentCache ?? throw new ArgumentNullException(nameof(instrumentCache));
    }


  private const string GetIdSql = """
    SELECT i.id
    FROM instruments i
    INNER JOIN exchanges e
      ON e.id = i.exchange_id
    WHERE e.name = @Exchange
      AND i.symbol = @Symbol;
  """;

  private const string GetInstrumentsSql = """
    SELECT i.id, e.name, i.symbol 
    FROM instruments i
    INNER JOIN exchanges e
      ON e.id = i.exchange_id;
  """;

  public async Task<long> GetIdAsync(
    InstrumentKey instrumentKey,
    CancellationToken ct
  ) {
    if (_instrumentCache.TryGet(instrumentKey, out var id))
      return id;

    id = await GetDatabaseIdAsync(instrumentKey, ct);
    _instrumentCache.Add(instrumentKey, id);

    return id;
  }

  private async Task<long> GetDatabaseIdAsync(
    InstrumentKey instrumentKey,
    CancellationToken ct
  ) {
    await using var connection = await _connectionFactory.CreateAsync(ct);
    await using var command = new NpgsqlCommand(GetIdSql, connection);

    command.Parameters.Add(new NpgsqlParameter("Exchange", NpgsqlDbType.Text) {
      Value = instrumentKey.Exchange.Value
    });

    command.Parameters.Add(new NpgsqlParameter("Symbol", NpgsqlDbType.Text) {
      Value = instrumentKey.Symbol.Value
    });

    object? result = await command.ExecuteScalarAsync(ct);

    if (result is null || result is DBNull)
      throw new InstrumentNotFoundException(instrumentKey);
    
    return (long)result;
  }

  public async Task<IReadOnlyDictionary<InstrumentKey, long>> GetMappingsAsync(CancellationToken ct) {
    await using var connection = await _connectionFactory.CreateAsync(ct);
    await using var command = new NpgsqlCommand(GetInstrumentsSql, connection);

    Dictionary<InstrumentKey, long> mappings = new();
    await using  var reader = await command.ExecuteReaderAsync();

    while (await reader.ReadAsync()) {
      long instrumentId = reader.GetInt64(0);

      Exchange exchange = new(reader.GetString(1));
      Symbol symbol = new Symbol(reader.GetString(2));

      InstrumentKey instrumentKey = new(exchange, symbol);
      mappings.Add(instrumentKey, instrumentId);

    }
    return mappings;
  }
}
