namespace TraderDashboard.Domain.Exceptions;


public class InvalidSymbolException : DomainException {
  public InvalidSymbolException() : base("Invalid symbol.") { }
}
