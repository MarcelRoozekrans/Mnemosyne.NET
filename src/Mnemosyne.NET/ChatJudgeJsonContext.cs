using System.Text.Json.Serialization;

namespace Mnemosyne.NET;

/// <summary>Source-generated JSON metadata for <see cref="ChatJudgeState"/>, so serializing it needs no reflection.</summary>
/// <remarks>
/// The reply is not read through this context: the generated deserializer takes the last of two duplicate keys silently,
/// so <see cref="ChatReasonletEvaluator"/> reads the reply's properties itself.
/// </remarks>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ChatJudgeState))]
internal sealed partial class ChatJudgeJsonContext : JsonSerializerContext;
