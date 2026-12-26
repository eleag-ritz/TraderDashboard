namespace TraderDashboard.Domain.Exceptions;


public class InvalidPriceException : DomainException {
  public InvalidPriceException(decimal value)
  : base($"Price: {value:C} must be greater than zero.") { }
}
