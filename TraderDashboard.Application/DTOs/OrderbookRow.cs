using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Application.DTOs; 

public sealed record OrderbookRow {

  public required long InstrumentId { get; init; }
  public required Guid CollectorId { get; init; }
  public required long ConnectionEpoch { get; init; }
  public required DateTimeOffset ExchangeTimestamp { get; init; }
  public required decimal Price { get; init; }
  public required decimal Quantity { get; init; }
  public required BookSide Side { get; init; }
  public required UpdateType UpdateType { get; init; }
  public long SequenceNumber { get; init; }
}

public enum UpdateType {
  Upsert = 0,
  Remove = 1,
}