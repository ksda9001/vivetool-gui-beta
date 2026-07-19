using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;

namespace ViVeManager.Interop;

public interface INativeFeatureStore : IFeatureStore
{
    Task<IReadOnlyList<MutationItemResult>> ApplyAsync(
        IReadOnlyList<FeatureMutation> mutations,
        CancellationToken cancellationToken);
}
