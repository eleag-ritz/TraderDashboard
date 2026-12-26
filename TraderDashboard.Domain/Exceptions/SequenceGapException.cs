namespace TraderDashboard.Domain.Exceptions; 


public class SequenceGapException : DomainException {
  public SequenceGapException(long current, long received)
    : base($"Sequence number gap detected, current: {current}, received: {received}") { }
}
