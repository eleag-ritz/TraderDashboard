using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Infrastructure.Exceptions; 

public sealed class ExchangeNotFoundException : Exception {
  public ExchangeNotFoundException(string message)
    : base(message) { }
}
