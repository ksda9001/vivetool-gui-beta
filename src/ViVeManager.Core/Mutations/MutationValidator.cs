using ViVeManager.Core.Features;

namespace ViVeManager.Core.Mutations;

public static class MutationValidator
{
    private static readonly HashSet<FeaturePriority> ImmutablePriorities =
    [
        FeaturePriority.ImageDefault,
        FeaturePriority.EKB,
        FeaturePriority.ImageDefaultEditionOverride,
        FeaturePriority.Security,
        FeaturePriority.ImageOverride,
    ];

    public static ValidationResult Validate(MutationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new List<string>();
        var distinctIds = request.FeatureIds.Distinct().ToArray();

        if (distinctIds.Length == 0)
        {
            errors.Add("At least one feature ID is required.");
        }

        if (distinctIds.Length > 256)
        {
            errors.Add("No more than 256 feature IDs may be changed at once.");
        }

        if (distinctIds.Contains(0u))
        {
            errors.Add("Feature ID 0 is invalid.");
        }

        if (request.FeatureIds.Count != distinctIds.Length)
        {
            errors.Add("Feature IDs must be distinct.");
        }

        if (request.Stores == FeatureStoreSelection.None ||
            (request.Stores & ~FeatureStoreSelection.Both) != 0)
        {
            errors.Add("At least one valid feature store is required.");
        }

        if (request.Variant > 63)
        {
            errors.Add("Variant must be between 0 and 63.");
        }

        if ((request.PayloadKind & ~(FeaturePayloadKind.Resident | FeaturePayloadKind.External)) != 0)
        {
            errors.Add("Payload kind is invalid.");
        }

        if (!Enum.IsDefined(request.Priority))
        {
            errors.Add("Priority is invalid.");
        }
        else if (ImmutablePriorities.Contains(request.Priority))
        {
            errors.Add($"Priority {request.Priority} is immutable.");
        }

        if (!Enum.IsDefined(request.Operation))
        {
            errors.Add("Operation is invalid.");
        }

        if (request.Priority == FeaturePriority.UserPolicy &&
            (request.Variant != 0 || request.PayloadKind != FeaturePayloadKind.None || request.Payload != 0))
        {
            errors.Add("UserPolicy requests cannot contain variant or payload values.");
        }

        return new(errors);
    }
}
