using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Infrastructure.Interfaces;


public interface IExchangeParser {
  ExchangeMessage Parse(ReadOnlyMemory<byte> payload);
}
