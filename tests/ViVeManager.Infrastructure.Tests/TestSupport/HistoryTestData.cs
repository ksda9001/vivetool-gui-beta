using System.Text.Json;
using ViVeManager.Core.Features;
using ViVeManager.Core.History;
using ViVeManager.Core.Mutations;
using ViVeManager.Infrastructure.History;

namespace ViVeManager.Infrastructure.Tests.TestSupport;

internal static class HistoryTestData
{
    public static OperationHistoryRecord Success(Guid id, uint featureId)
    {
        var before = new FeatureConfiguration(featureId, FeatureStoreKind.Runtime, FeaturePriority.User,
            FeatureEnabledState.Disabled, false, false, 0, FeaturePayloadKind.None, 0);
        var after = before with { EnabledState = FeatureEnabledState.Enabled };
        var mutation = new FeatureMutation(featureId, FeatureStoreKind.Runtime, FeaturePriority.User,
            FeatureOperation.Enable, FeatureEnabledState.Enabled, 0, FeaturePayloadKind.None, 0);
        var item = new OperationHistoryItem(mutation, before, after,
            new(featureId, FeatureStoreKind.Runtime, true, 0, null));
        return new(1, id, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddSeconds(1),
            FeatureOperation.Enable, OperationOutcome.Success, [item],
            new("10.0.26100", "X64", "1.0.0"), true, null, null);
    }

    public static string Serialize(OperationHistoryRecord record) =>
        JsonSerializer.Serialize(record, HistoryJsonContext.Default.OperationHistoryRecord);
}
