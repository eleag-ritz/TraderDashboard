namespace TraderDashboard.Domain.Exceptions;


public class InvalidTradeException: DomainException {
  public InvalidTradeException(string msg) : base(msg) { }
}
