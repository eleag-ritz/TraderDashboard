namespace TraderDashboard.Domain.Exceptions; 

public class InvalidOrderBookUpdateException : DomainException {
  public InvalidOrderBookUpdateException(string msg)
    : base(msg) { }
}
