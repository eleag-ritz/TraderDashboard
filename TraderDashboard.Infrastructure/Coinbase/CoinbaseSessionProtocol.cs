using System.Buffers;
using System.Collections;
using System.Diagnostics.SymbolStore;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TraderDashboard.Infrastructure.Interfaces;

namespace TraderDashboard.Infrastructure.Coinbase; 

public sealed class CoinbaseSessionProtocol : IExchangeSessionProtocol {
  public static class Channels {
    public const string Level2 = "level2";
    public const string L2Data = "l2_data";
    public const string MarketTrades = "market_trades";
    public const string Heartbeats = "heartbeats";
    public const string Subscriptions = "subscriptions";

    public static string ToDataChannel(string subscribeName) => subscribeName switch {
      Level2 => L2Data,
      _ => subscribeName
    };
  }

  private readonly CoinbaseJwtProvider _jwt;
  private readonly Uri _endpoint;

  public string Exchange => "coinbase";
  public Uri Endpoint => _endpoint;

  public TimeSpan SubscribeSpacing => TimeSpan.FromMilliseconds(150);

  public CoinbaseSessionProtocol(CoinbaseJwtProvider jwt, Uri? endpoint = null) {
    _jwt = jwt;
    _endpoint = endpoint ?? new Uri("wss://advanced-trade-ws.coinbase.com");
  }

  public void ConfigureSocket(ClientWebSocket socket) {
    socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(10);
  }

  public async ValueTask<IReadOnlyList<ReadOnlyMemory<byte>>> BuildSubscribeFrame(
    IReadOnlyList<string> products,
    IReadOnlyList<string> channels,
    CancellationToken ct) {
    var frames = new List<ReadOnlyMemory<byte>>(channels.Count);

    foreach (string channel in channels)
      frames.Add(BuildFrame("subscribe", channel, products));

    await Task.CompletedTask;
    return frames;
  }

  public async ValueTask<IReadOnlyList<ReadOnlyMemory<byte>>> BuildSubscribeFramesAsync(
    IReadOnlyList<string> products,
    IReadOnlyList<string> channels,
    CancellationToken ct) {
    var frames = new List<ReadOnlyMemory<byte>>(channels.Count);

    foreach (string channel in channels)
      frames.Add(BuildFrame("subscribe", channel, products));

    await Task.CompletedTask;
    return frames;
  }

  public ReadOnlyMemory<byte> BuildUnsubscribeFrame(
    string channel,
    IReadOnlyList<string> products) =>
    BuildFrame("unsubscribe", channel, products);

  public ReadOnlyMemory<byte> BuildFrame(
    string type,
    string channel,
    IReadOnlyList<string> products) {
    var buffer = new ArrayBufferWriter<byte>(512);
    using var writer = new Utf8JsonWriter(buffer);

    writer.WriteStartObject();
    writer.WriteString("type", type);
    writer.WriteString("channel", channel);

    writer.WriteStartArray("product_ids");
    foreach (string product in products)
      writer.WriteStringValue(product);
    writer.WriteEndArray();

    writer.WriteString("jwt", _jwt.Mint());

    writer.WriteEndArray();
    writer.Flush();

    return buffer.WrittenMemory;
  }

  public bool TryReadSubscriptionConfirmation(
    ReadOnlySpan<byte> payload, 
    out IReadOnlyList<string> channels) {
    channels = Array.Empty<string>();

    if (!ContainsSubscription(payload)) {
      return false;
    }
    try {
      using JsonDocument document = JsonDocument.Parse(payload.ToArray());

      if (!document.RootElement.TryGetProperty("events", out JsonElement events)) {
        return false;
      }

      var confirmed = new List<string>();

      foreach (JsonElement evt in events.EnumerateArray()) {
        if (!evt.TryGetProperty("subscriptions", out JsonElement subscriptions))
          continue;

        foreach (JsonProperty property in subscriptions.EnumerateObject())
          confirmed.Add(property.Name);
      }

      channels = confirmed;

      return confirmed.Count > 0;
    }
    catch (JsonException) {
      return false;
    }
  }

  public bool ContainsSubscription(ReadOnlySpan<byte> payload) {
    var reader = new Utf8JsonReader(payload);

    while (reader.Read()) {
      if (reader.TokenType == JsonTokenType.PropertyName)
        continue;
      if (!reader.ValueTextEquals("channel"u8))
        continue;

      return reader.Read() 
        && reader.TokenType == JsonTokenType.String
        && reader.ValueTextEquals(Channels.Subscriptions);
    }

    return false;
  }
}


public sealed class CoinbaseJwtProvider : IDisposable {
  private readonly ECDsa _key;
  private readonly string _keyName;
  private readonly Lock _gate = new();

  public CoinbaseJwtProvider(string keyName, string privateKeyPem) {
    _keyName = keyName;
    _key = ECDsa.Create();
    _key.ImportFromPem(privateKeyPem);
  }

  public string Mint() {
    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    string header = JsonSerializer.Serialize(new {
      alg = "ES256",
      kid = _keyName,
      typ = "JWT",
      nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16))
    });

    string payload = JsonSerializer.Serialize(new {
      lss = "cdp",
      sub = _keyName,
      nbg = now,
      exp = now + 120
    });

    string signingInput = $"{Base64Url(Encoding.UTF8.GetBytes(header))}.{Base64Url(Encoding.UTF8.GetBytes(payload))}";

    byte[] signature;

    lock (_gate) {
      signature = _key.SignData(
        Encoding.UTF8.GetBytes(signingInput),
        HashAlgorithmName.SHA256,
        DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
    }

    return $"{signingInput}.{Base64Url(signature)}";
  }

  private static string Base64Url(ReadOnlySpan<byte> bytes) =>
    Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

  public void Dispose() => _key.Dispose();
}

