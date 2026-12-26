using System.Globalization;
using System.Text.Json;
using TraderDashboard.Domain.ValueObjects;
using TraderDashboard.Infrastructure.Exceptions;
using TraderDashboard.Infrastructure.Interfaces;

namespace TraderDashboard.Infrastructure.Configuration;


public abstract class JsonExchangeParser : IExchangeParser {

  public ExchangeMessage Parse(ReadOnlyMemory<byte> payload) {
    using JsonDocument doc = JsonDocument.Parse(payload);
    return ParseCore(doc.RootElement);
  }

  protected abstract ExchangeMessage ParseCore(JsonElement root);

  protected virtual SequenceMark ReadSequence(JsonElement root) => SequenceMark.None;

  protected static JsonElement GetProperty(JsonElement element, string prop) {
    if (!element.TryGetProperty(prop, out var property))
      throw new ProtocolException($"Missing property: {prop}");
    return property;
  }

  protected static string GetString(JsonElement element, string prop) {
    return GetProperty(element, prop).GetString()!;
  }

  protected static decimal GetDecimal(JsonElement element, string prop) {
    var value = GetString(element, prop);

    if (!decimal.TryParse(value, NumberStyles.Number, 
      CultureInfo.InvariantCulture, out decimal result)) {
      throw new ProtocolException($"Property '{prop}' has invalid decimal value '{value}'");
    }
    return result;
  }

  protected static long GetLong(JsonElement element, string prop) {
    return GetProperty(element, prop).GetInt64();
  }

  protected static DateTimeOffset GetDateTimeOffset(JsonElement element, string prop) {
    return GetProperty(element, prop).GetDateTimeOffset()!;
  }

  protected static T ParseEnum<T>(
    string value,
    IReadOnlyDictionary<string, T> mapping
  ) where T: struct, Enum {
    if (mapping.TryGetValue(value, out var t)) 
      return t;
    throw new ProtocolException($"Unsupported {typeof(T).Name}: '{value}'.");
  }
}