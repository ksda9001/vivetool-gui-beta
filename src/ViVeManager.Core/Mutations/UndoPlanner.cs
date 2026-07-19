using ViVeManager.Core.Features;
using ViVeManager.Core.History;

namespace ViVeManager.Core.Mutations;

public static class UndoPlanner
{
    public static IReadOnlyList<FeatureMutation> Create(OperationHistoryRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var mutations = new List<FeatureMutation>();

        foreach (var item in record.Items.Where(item => item.Result.Succeeded))
        {
            if (item.Before is null)
            {
                mutations.Add(new(item.Mutation.FeatureId, item.Mutation.Store, item.Mutation.Priority,
                    FeatureOperation.Reset, FeatureEnabledState.Default, 0, FeaturePayloadKind.None, 0));
                continue;
            }

            var operation = item.Before.EnabledState switch
            {
                FeatureEnabledState.Enabled => FeatureOperation.Enable,
                FeatureEnabledState.Disabled => FeatureOperation.Disable,
                FeatureEnabledState.Default => FeatureOperation.Reset,
                _ => throw new ArgumentOutOfRangeException(nameof(record)),
            };
            mutations.Add(new(item.Before.FeatureId, item.Before.Store, item.Before.Priority, operation,
                item.Before.EnabledState, item.Before.Variant, item.Before.PayloadKind, item.Before.Payload));
        }

        return mutations;
    }
}
