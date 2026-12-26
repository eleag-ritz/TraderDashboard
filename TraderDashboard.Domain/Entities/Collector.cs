using TraderDashboard.Domain.Enums;

namespace TraderDashboard.Domain.Entities; 

public sealed class Collector: BaseEntity<Guid> {

  public string Hostname { get; }
  public string Version { get; }

  public DateTimeOffset StartedAt { get; }
  public CollectorStatus Status { get; }

  public Collector(
    Guid id,
    string hostname,
    string version,
    DateTimeOffset startedAt,
    CollectorStatus status
  ) : base(id) {
    Hostname = hostname;
    Version = version;
    StartedAt = startedAt;
    Status = status;
  }
}
