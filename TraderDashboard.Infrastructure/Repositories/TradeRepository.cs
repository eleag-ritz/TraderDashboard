using Npgsql;
using NpgsqlTypes;
using TraderDashboard.Application.DTOs;
using TraderDashboard.Application.Interfaces.Repositories;
using TraderDashboard.Infrastructure.Configuration;
using TraderDashboard.Infrastructure.Exceptions;

namespace TraderDashboard.Infrastructure.Repositories;


public class TradeRepository : ITradeRepository {
  private IDbConnectionFactory _connectionFactory { get; }

  private const string CopyStageSql = """
    COPY trades_stage (
      exchange_trade_id, instrument_id, collector_id, connection_epoch,
      exchange_ts, price, size, side, sequence_num
    ) FROM STDIN (FORMAT BINARY);
  """;

  private const string MergeSql = """
    INSERT INTO trades (
      exchange_trade_id, instrument_id, collector_id, connection_epoch,
      exchange_ts, price, size, side, sequence_num
    )
    SELECT 
      exchange_trade_id, instrument_id, collector_id, connection_epoch,
      exchange_ts, price, size, side, sequence_num
    FROM trades_stage
    ON CONFLICT (instrument_id, exchange_ts, exchange_trade_id) DO NOTHING;
  """;


  public TradeRepository(IDbConnectionFactory connectionFactory) {
    ArgumentNullException.ThrowIfNull(connectionFactory);

    _connectionFactory = connectionFactory;
  }

  public async Task CopyBatchAsync(
    IReadOnlyList<TradeRow> rows,
    CancellationToken ct
  ) {
    if (rows.Count == 0)
      return;
    
    await using var connection = await _connectionFactory.CreateAsync(ct);
    await using NpgsqlTransaction tx = await connection.BeginTransactionAsync(ct);

    try {
      await using (var writer = await connection.BeginBinaryImportAsync(CopyStageSql, ct)) {
        foreach (var row in rows) {
          await writer.StartRowAsync(ct);

          await writer.WriteAsync(row.ExchangeTradeId, NpgsqlDbType.Text, ct);
          await writer.WriteAsync(row.InstrumentId, NpgsqlDbType.Bigint, ct);
          await writer.WriteAsync(row.CollectorId, NpgsqlDbType.Uuid, ct);
          await writer.WriteAsync(row.ConnectionEpoch, NpgsqlDbType.Bigint, ct);
          await writer.WriteAsync(row.ExchangeTimestamp, NpgsqlDbType.TimestampTz, ct);
          await writer.WriteAsync(row.Price, NpgsqlDbType.Numeric, ct);
          await writer.WriteAsync(row.Size, NpgsqlDbType.Numeric, ct);
          await writer.WriteAsync((short)row.Side, NpgsqlDbType.Smallint, ct);
          await writer.WriteAsync(row.SequenceNumber, NpgsqlDbType.Bigint, ct);
        }
        await writer.CompleteAsync(ct);
      }
      await using (var merge = new NpgsqlCommand(MergeSql, connection, tx)) {
        await merge.ExecuteNonQueryAsync(ct);
      }

      await tx.CommitAsync(ct);
    }
    catch (Exception ex) {
      await tx.RollbackAsync(CancellationToken.None);
      throw new CopyBatchException($"Failed to copy trades.", ex);
    }
  }

}
