using static System.Buffers.Binary.BinaryPrimitives;
using System.IO.Hashing;

namespace TraderDashboard.Application.DTOs;

public static class WalRow {
  public const uint Magic = 0x314C4157;
  public const int HeaderSize = 32;
  public const int TrailerSize = 4;
  public const int OverHead = HeaderSize + TrailerSize;

  public const int MaxLength = 64 * 1024 * 1024;

  public static int SizeOf(int payloadLength) => OverHead + payloadLength;

  public static void Write(
    Span<byte> destination,
    in FrameHeader header,
    ReadOnlySpan<byte> payload) {
    WriteUInt32LittleEndian(destination, Magic);
    WriteInt64LittleEndian(destination[4..], header.Epoch);
    WriteInt64LittleEndian(destination[12..], header.LocalSequence);
    WriteInt64LittleEndian(destination[20..], header.ReceivedAtUtcTicks);
    WriteInt32LittleEndian(destination[28..], payload.Length);

    payload.CopyTo(destination[HeaderSize..]);

    int bodyLength = HeaderSize + payload.Length;

    WriteUInt32LittleEndian(
      destination[bodyLength..],
      Crc32.HashToUInt32(destination[..bodyLength]));
  }

  public enum DecodeStatus {
    Ok = 0,
    Incomplete = 1,
    Corrupt = 2
  }

  public static DecodeStatus TryRead(
    ReadOnlySpan<byte> source,
    out FrameHeader header,
    out Range payload,
    out int consumed
  ) {
    header = default;
    payload = default;
    consumed = 0;

    if (source.Length < HeaderSize) {
      return DecodeStatus.Ok;
    }

    if (ReadUInt32LittleEndian(source) != Magic)
      return DecodeStatus.Corrupt;

    long epoch = ReadInt64LittleEndian(source[4..]);
    long localSeq = ReadInt64LittleEndian(source[12..]);
    long ticks = ReadInt64LittleEndian(source[20..]);
    int length = ReadInt32LittleEndian(source[28..]);

    if (length < 0 || length > MaxLength)
      return DecodeStatus.Corrupt;

    int total = OverHead + length;

    if (source.Length < total)
      return DecodeStatus.Incomplete;

    int bodyLength = HeaderSize + length;
    uint expected = ReadUInt32LittleEndian(source[bodyLength..]);

    if (Crc32.HashToUInt32(source[..bodyLength]) != expected)
      return DecodeStatus.Corrupt;

    header = new FrameHeader(epoch, localSeq, ticks);
    payload = HeaderSize..bodyLength;
    consumed = total;

    return DecodeStatus.Ok;
  }
} 

