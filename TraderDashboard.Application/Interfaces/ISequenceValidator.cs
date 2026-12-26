using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 

public interface ISequenceValidator {

  Exchange Exchange { get; }

  ContinuityResult Validate(ExchangeMessage message);
  void Reset();
  void ResetScope(SequenceMark scope);
}
