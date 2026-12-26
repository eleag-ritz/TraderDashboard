namespace TraderDashboard.Domain.Exceptions; 


public class UnsupportedOrderBookUpdateException : DomainException {
  public UnsupportedOrderBookUpdateException(string updateName)
    : base($"Unsupported orderBook update type: {updateName}") { }
}
