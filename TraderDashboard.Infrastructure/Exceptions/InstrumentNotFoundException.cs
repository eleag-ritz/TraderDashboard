using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Infrastructure.Exceptions; 

public class InstrumentNotFoundException : Exception {
  public InstrumentNotFoundException(InstrumentKey instrumentKey) 
    : base($"Instrument: {instrumentKey.Symbol.Value} {instrumentKey.Exchange.Value}")  { }
}
