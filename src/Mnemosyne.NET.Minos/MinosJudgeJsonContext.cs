using System.Text.Json.Serialization;

namespace Mnemosyne.NET.Minos;

/// <summary>Source-generated JSON metadata for <see cref="MinosJudgeState"/>, so serializing it needs no reflection.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(MinosJudgeState))]
internal sealed partial class MinosJudgeJsonContext : JsonSerializerContext;
