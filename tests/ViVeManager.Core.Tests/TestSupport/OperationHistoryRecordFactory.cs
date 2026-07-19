using ViVeManager.Core.Features;
using ViVeManager.Core.History;
using ViVeManager.Core.Mutations;

namespace ViVeManager.Core.Tests.TestSupport;

internal static class OperationHistoryRecordFactory
{
    public static OperationHistoryRecord SuccessWithMissingBefore(uint featureId, FeatureStoreKind store)
    {
        var mutation = Enable(featureId, store);
        return Create([new(mutation, null, Enabled(featureId, store), Success(featureId, store))], true);
    }

    public static OperationHistoryRecord SuccessWithExistingBefore(uint featureId, FeatureStoreKind store)
    {
        var mutation = Enable(featureId, store);
        return Create([new(mutation, Disabled(featureId, store), Enabled(featureId, store), Success(featureId, store))], true);
    }

    public static OperationHistoryRecord PartialSuccess()
    {
        var first = Enable(7, FeatureStoreKind.Runtime);
        var second = Enable(8, FeatureStoreKind.Boot);
        return Create(
        [
            new(first, Disabled(7, FeatureStoreKind.Runtime), Enabled(7, FeatureStoreKind.Runtime),
                Success(7, FeatureStoreKind.Runtime)),
            new(second, Disabled(8, FeatureStoreKind.Boot), null,
                new(8, FeatureStoreKind.Boot, false, unchecked((int)0xC0000022), "Access denied")),
        ], true, OperationOutcome.PartialFailure);
    }

    private static OperationHistoryRecord Create(
        IReadOnlyList<OperationHistoryItem> items,
        bool canUndo,
        OperationOutcome outcome = OperationOutcome.Success) =>
        new(1, Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            new DateTimeOffset(2026, 7, 20, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 20, 10, 0, 1, TimeSpan.Zero),
            FeatureOperation.Enable, outcome, items,
            new("10.0.26100", "X64", "1.0.0"), canUndo, null, null);

    private static FeatureMutation Enable(uint id, FeatureStoreKind store) =>
        new(id, store, FeaturePriority.User, FeatureOperation.Enable, FeatureEnabledState.Enabled,
            0, FeaturePayloadKind.None, 0);

    private static FeatureConfiguration Enabled(uint id, FeatureStoreKind store) =>
        new(id, store, FeaturePriority.User, FeatureEnabledState.Enabled, false, false,
            0, FeaturePayloadKind.None, 0);

    private static FeatureConfiguration Disabled(uint id, FeatureStoreKind store) =>
        new(id, store, FeaturePriority.User, FeatureEnabledState.Disabled, false, false,
            5, FeaturePayloadKind.Resident, 31);

    private static MutationItemResult Success(uint id, FeatureStoreKind store) =>
        new(id, store, true, 0, null);
}
