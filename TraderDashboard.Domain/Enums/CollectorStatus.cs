namespace TraderDashboard.Domain.Enums;

public enum CollectorStatus : short {
  Starting = 0,
  Running = 1,
  Stopping = 2,
  Stopped = 3,
  Faulted = 4
}