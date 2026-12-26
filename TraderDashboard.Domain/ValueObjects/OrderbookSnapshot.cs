using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Domain.ValueObjects; 

public sealed record OrderbookSnapshot(
  Symbol Symbol,
  IReadOnlyList<OrderbookLevel> Levels
  );

public sealed record OrderbookLevel(
  BookSide Side,
  PriceLevel PriceLevel);