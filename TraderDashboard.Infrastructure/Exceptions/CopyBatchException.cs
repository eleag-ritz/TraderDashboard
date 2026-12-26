namespace TraderDashboard.Infrastructure.Exceptions; 

public sealed class CopyBatchException : Exception {
  public CopyBatchException(string message, Exception ex)
    : base (message, ex) { }
}
