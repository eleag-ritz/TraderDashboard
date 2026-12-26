namespace TraderDashboard.Domain.Exceptions;


public class InvalidTradeIdException : DomainException {

  public InvalidTradeIdException()
  : base("Invalid Trade Id.") { }

}
