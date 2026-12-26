namespace TraderDashboard.Domain.Entities;


public abstract class BaseEntity<TId> where TId : notnull {
  public TId Id { get; }

  protected BaseEntity(TId id) {
    ArgumentNullException.ThrowIfNull(id);

    Id = id;
  }
}
