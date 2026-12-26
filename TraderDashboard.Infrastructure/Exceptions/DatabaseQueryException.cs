namespace TraderDashboard.Infrastructure.Exceptions; 

public class DatabaseQueryException : Exception {
  public DatabaseQueryException(string message)
    : base(message) { }
}
