namespace TraderDashboard.Domain.Exceptions; 

public class InvalidSequenceNumberException : DomainException {
  public InvalidSequenceNumberException(long value)
    : base($"Invalid sequence number: {value:C}"){ }
}
