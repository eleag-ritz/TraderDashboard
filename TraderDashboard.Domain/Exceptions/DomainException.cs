namespace TraderDashboard.Domain.Exceptions;


public abstract class DomainException : Exception {
  protected DomainException(string message) { }
}
