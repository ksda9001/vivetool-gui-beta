using System.Text.Json.Serialization;
using ViVeManager.Core.History;

namespace ViVeManager.Infrastructure.History;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = false,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(OperationHistoryRecord))]
public sealed partial class HistoryJsonContext : JsonSerializerContext;
