using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;

namespace ViVeManager.Core.History;

public enum OperationOutcome
{
    Success,
    PartialFailure,
    Failed,
    Canceled,
}

public sealed record OperationEnvironmentSnapshot(
    string WindowsBuild,
    string Architecture,
    string AppVersion);

public sealed record OperationHistoryItem(
    FeatureMutation Mutation,
    FeatureConfiguration? Before,
    FeatureConfiguration? After,
    MutationItemResult Result);

public sealed record OperationHistoryRecord(
    int SchemaVersion,
    Guid Id,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    FeatureOperation Operation,
    OperationOutcome Outcome,
    IReadOnlyList<OperationHistoryItem> Items,
    OperationEnvironmentSnapshot Environment,
    bool CanUndo,
    Guid? UndoesRecordId,
    string? Error);
