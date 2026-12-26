using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.DTOs; 

public sealed record ExchangeConnectionContext(Exchange Exchange, Guid Id);