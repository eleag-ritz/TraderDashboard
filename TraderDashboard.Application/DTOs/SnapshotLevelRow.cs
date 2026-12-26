using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Application.DTOs; 

public readonly record struct SnapshotLevelRow(
  BookSide side,
  decimal Price,
  decimal Quantity);
