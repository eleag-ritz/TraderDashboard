using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Application.DTOs;

public sealed record TradeRow {
  public required string ExchangeTradeId { get; init; }

  public required long InstrumentId { get; init; }

  public required Guid CollectorId { get; init; }
  
  public required long ConnectionEpoch { get; init; }

  public required DateTimeOffset ExchangeTimestamp { get; init; }

  public required decimal Price { get; init; }

  public required decimal Size { get; init; }

  public required TradeSide Side { get; init; }

  public required long SequenceNumber { get; init; }
}
