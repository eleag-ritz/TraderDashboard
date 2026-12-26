namespace TraderDashboard.Infrastructure.Exceptions; 

public class ProtocolException : Exception {
  public ProtocolException(string message) : base(message) { }
}
