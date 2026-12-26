using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Domain.ValueObjects;

public readonly record struct ContinuityResult(
  ContinuityStatus Status,
  string Scope,
  long Expected,
  long Observed) {

  public bool InvalidatesState => Status is ContinuityStatus.Gap;
  
  public long MissingCount => 
    Status is ContinuityStatus.Gap ? Observed - Expected : 0;


}
