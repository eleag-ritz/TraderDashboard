namespace TraderDashboard.Domain.Exceptions;


public class InvalidQuantityException : DomainException {
  public InvalidQuantityException(decimal value) 
    : base($"Invalid quantity. {value:C}") { }
}
