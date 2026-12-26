using Npgsql;
using TraderDashboard.Domain.ValueObjects;

namespace TraderDashboard.Application.Interfaces; 

public interface ISequenceGapRepository {
  Task CopyBatchAsync(
    NpgsqlConnection connection,  
    NpgsqlTransaction tx,
    IReadOnlyCollection<SequenceGap> gaps, 
    CancellationToken ct);
}
