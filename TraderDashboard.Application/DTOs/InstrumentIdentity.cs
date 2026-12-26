namespace TraderDashboard.Application.DTOs; 

public readonly record struct InstrumentIdentity(
  string Exchange,
  string Symbol
);