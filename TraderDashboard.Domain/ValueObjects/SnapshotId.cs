using System.Security.Cryptography;
using System.Text;

namespace TraderDashboard.Domain.ValueObjects; 

public static class SnapshotId {
  public static Guid Derive(
    Guid collectorId,
    string shardId,
    long connectionEpoch,
    long sequenceNumber,
    long instrumentId) {
    byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(
      $"{collectorId:N}|{shardId}|{connectionEpoch}|{sequenceNumber}|{instrumentId}"));

    Span<byte> bytes = hash.AsSpan(0,16);

    bytes[6] = (byte)((bytes[6] & 0x0F) | 0x80);
    bytes[8] = (byte)((bytes[8] & 0x3F) | (0x80));

    return new Guid(bytes);
  }
}
