using ViVeManager.Core.Features;

namespace ViVeManager.Core.Mutations;

public static class MutationPlanner
{
    public static IReadOnlyList<FeatureMutation> Create(MutationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var state = request.Operation switch
        {
            FeatureOperation.Enable => FeatureEnabledState.Enabled,
            FeatureOperation.Disable => FeatureEnabledState.Disabled,
            FeatureOperation.Reset => FeatureEnabledState.Default,
            _ => throw new ArgumentOutOfRangeException(nameof(request)),
        };
        var stores = Stores(request.Stores);
        var mutations = new List<FeatureMutation>();

        foreach (var featureId in request.FeatureIds.Distinct().Order())
        {
            foreach (var store in stores)
            {
                var isReset = request.Operation == FeatureOperation.Reset;
                mutations.Add(new(featureId, store, request.Priority, request.Operation, state,
                    isReset ? 0 : request.Variant,
                    isReset ? FeaturePayloadKind.None : request.PayloadKind,
                    isReset ? 0 : request.Payload));
            }
        }

        return mutations;
    }

    private static IReadOnlyList<FeatureStoreKind> Stores(FeatureStoreSelection stores) => stores switch
    {
        FeatureStoreSelection.Runtime => [FeatureStoreKind.Runtime],
        FeatureStoreSelection.Boot => [FeatureStoreKind.Boot],
        FeatureStoreSelection.Both => [FeatureStoreKind.Runtime, FeatureStoreKind.Boot],
        _ => throw new ArgumentOutOfRangeException(nameof(stores)),
    };
}
