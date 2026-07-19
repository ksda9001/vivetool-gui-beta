using Albacore.ViVe;
using Albacore.ViVe.NativeEnums;
using Albacore.ViVe.NativeStructs;
using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;

namespace ViVeManager.Interop;

public sealed class NativeFeatureStore : INativeFeatureStore
{
    public Task<IReadOnlyList<FeatureConfiguration>> QueryAllAsync(
        FeatureStoreKind store,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var native = FeatureManager.QueryAllFeatureConfigurations(Map(store), out var status);
        if (status != 0)
        {
            throw new FeatureStoreException(store, status, NativeStatus.Format(status));
        }

        return Task.FromResult<IReadOnlyList<FeatureConfiguration>>(
            native.Select(configuration => Map(configuration, store)).ToArray());
    }

    public Task<FeatureConfiguration?> QueryAsync(
        uint featureId,
        FeatureStoreKind store,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var configuration = FeatureManager.QueryFeatureConfiguration(featureId, Map(store), out var status);
        if (status != 0 && !NativeStatus.IsNotFound(status))
        {
            throw new FeatureStoreException(store, status, NativeStatus.Format(status));
        }

        return Task.FromResult(configuration is null ? null : Map(configuration.Value, store));
    }

    public Task<IReadOnlyList<MutationItemResult>> ApplyAsync(
        IReadOnlyList<FeatureMutation> mutations,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var results = new List<MutationItemResult>(mutations.Count);
        foreach (var group in mutations.GroupBy(mutation => mutation.Store))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var groupItems = group.ToArray();
            int status;
            try
            {
                status = FeatureManager.SetFeatureConfigurations(groupItems.Select(MapUpdate).ToArray(), Map(group.Key));
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                status = exception.HResult;
            }

            results.AddRange(groupItems.Select(mutation => new MutationItemResult(
                mutation.FeatureId,
                mutation.Store,
                status == 0,
                status,
                status == 0 ? null : NativeStatus.Format(status))));
        }

        return Task.FromResult<IReadOnlyList<MutationItemResult>>(results);
    }

    public static FeatureConfiguration Map(
        RTL_FEATURE_CONFIGURATION configuration,
        FeatureStoreKind store) =>
        new(configuration.FeatureId, store, (FeaturePriority)configuration.Priority,
            (FeatureEnabledState)configuration.EnabledState, configuration.IsWexpConfiguration,
            configuration.HasSubscriptions, configuration.Variant,
            (FeaturePayloadKind)configuration.VariantPayloadKind, configuration.VariantPayload);

    public static RTL_FEATURE_CONFIGURATION_UPDATE MapUpdate(FeatureMutation mutation) => new()
    {
        FeatureId = mutation.FeatureId,
        Priority = (RTL_FEATURE_CONFIGURATION_PRIORITY)mutation.Priority,
        EnabledState = (RTL_FEATURE_ENABLED_STATE)mutation.State,
        EnabledStateOptions = RTL_FEATURE_ENABLED_STATE_OPTIONS.None,
        Variant = mutation.Variant,
        VariantPayloadKind = (RTL_FEATURE_VARIANT_PAYLOAD_KIND)mutation.PayloadKind,
        VariantPayload = mutation.Payload,
        Operation = mutation.Operation == FeatureOperation.Reset
            ? RTL_FEATURE_CONFIGURATION_OPERATION.ResetState
            : RTL_FEATURE_CONFIGURATION_OPERATION.FeatureState |
              RTL_FEATURE_CONFIGURATION_OPERATION.VariantState,
    };

    private static RTL_FEATURE_CONFIGURATION_TYPE Map(FeatureStoreKind store) => store switch
    {
        FeatureStoreKind.Boot => RTL_FEATURE_CONFIGURATION_TYPE.Boot,
        FeatureStoreKind.Runtime => RTL_FEATURE_CONFIGURATION_TYPE.Runtime,
        _ => throw new ArgumentOutOfRangeException(nameof(store)),
    };
}
