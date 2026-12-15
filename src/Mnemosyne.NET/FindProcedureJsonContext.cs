using System.Text.Json.Serialization;

namespace Mnemosyne.NET;

/// <summary>Source-generated JSON metadata for the <c>find_procedure</c> result, so serializing it needs no reflection.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(FindProcedureItem[]))]
internal sealed partial class FindProcedureJsonContext : JsonSerializerContext;
