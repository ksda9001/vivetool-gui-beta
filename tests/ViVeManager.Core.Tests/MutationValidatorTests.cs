using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Core.Features;
using ViVeManager.Core.Mutations;

namespace ViVeManager.Core.Tests;

[TestClass]
public sealed class MutationValidatorTests
{
    [TestMethod]
    public void Validate_RejectsEmptyIdsAndImmutablePriority()
    {
        var empty = MutationValidator.Validate(new([], FeatureOperation.Enable,
            FeatureStoreSelection.Runtime, FeaturePriority.User, 0, FeaturePayloadKind.None, 0));
        Assert.IsFalse(empty.IsValid);
        CollectionAssert.Contains(empty.Errors.ToArray(), "At least one feature ID is required.");

        var immutable = MutationValidator.Validate(new([42], FeatureOperation.Enable,
            FeatureStoreSelection.Runtime, FeaturePriority.ImageDefault, 0, FeaturePayloadKind.None, 0));
        Assert.IsFalse(immutable.IsValid);
        CollectionAssert.Contains(immutable.Errors.ToArray(), "Priority ImageDefault is immutable.");
    }

    [TestMethod]
    public void Validate_RejectsVariantOver63AndAcceptsBoundedRequest()
    {
        Assert.IsFalse(MutationValidator.Validate(new([42], FeatureOperation.Enable,
            FeatureStoreSelection.Both, FeaturePriority.User, 64, FeaturePayloadKind.Resident, 1)).IsValid);
        Assert.IsTrue(MutationValidator.Validate(new([42], FeatureOperation.Disable,
            FeatureStoreSelection.Both, FeaturePriority.User, 63, FeaturePayloadKind.External, uint.MaxValue)).IsValid);
    }

    [TestMethod]
    public void Validate_RejectsUnsafeBatchAndPolicyPayloads()
    {
        var tooMany = Enumerable.Range(1, 257).Select(value => (uint)value).ToArray();
        Assert.IsFalse(MutationValidator.Validate(new(tooMany, FeatureOperation.Enable,
            FeatureStoreSelection.Runtime, FeaturePriority.User, 0, FeaturePayloadKind.None, 0)).IsValid);
        Assert.IsFalse(MutationValidator.Validate(new([1], FeatureOperation.Enable,
            FeatureStoreSelection.Runtime, FeaturePriority.UserPolicy, 1, FeaturePayloadKind.Resident, 1)).IsValid);
    }
}
