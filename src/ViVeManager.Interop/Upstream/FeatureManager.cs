/*
    ViVe - Windows feature configuration library
    Copyright (C) 2019-2025  @thebookisclosed

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.
*/

using Albacore.ViVe.NativeEnums;
using Albacore.ViVe.NativeMethods;
using Albacore.ViVe.NativeStructs;
using Microsoft.Win32;

namespace Albacore.ViVe;

public static class FeatureManager
{
    public static readonly RTL_FEATURE_CONFIGURATION_PRIORITY[] ImmutablePriorities =
    [
        RTL_FEATURE_CONFIGURATION_PRIORITY.ImageDefault,
        RTL_FEATURE_CONFIGURATION_PRIORITY.EKB,
        RTL_FEATURE_CONFIGURATION_PRIORITY.ImageDefaultEditionOverride,
        RTL_FEATURE_CONFIGURATION_PRIORITY.Security,
        RTL_FEATURE_CONFIGURATION_PRIORITY.ImageOverride,
    ];

    public static unsafe RTL_FEATURE_CONFIGURATION[] QueryAllFeatureConfigurations(
        RTL_FEATURE_CONFIGURATION_TYPE configurationType,
        out int status)
    {
        var firstStatus = Ntdll.RtlQueryAllFeatureConfigurations(configurationType, null, null, out var count);
        if (count == 0)
        {
            status = firstStatus;
            return [];
        }

        var configurations = new RTL_FEATURE_CONFIGURATION[count];
        fixed (RTL_FEATURE_CONFIGURATION* pointer = configurations)
        {
            status = Ntdll.RtlQueryAllFeatureConfigurations(configurationType, null, pointer, out count);
        }

        if (status != 0)
        {
            return [];
        }

        return count == configurations.Length ? configurations : configurations[..count];
    }

    public static RTL_FEATURE_CONFIGURATION? QueryFeatureConfiguration(
        uint featureId,
        RTL_FEATURE_CONFIGURATION_TYPE configurationType,
        out int status)
    {
        ulong changeStamp = 0;
        status = Ntdll.RtlQueryFeatureConfiguration(featureId, configurationType, ref changeStamp,
            out var configuration);
        return status == 0 ? configuration : null;
    }

    public static int SetFeatureConfigurations(
        RTL_FEATURE_CONFIGURATION_UPDATE[] updates,
        RTL_FEATURE_CONFIGURATION_TYPE configurationType)
    {
        foreach (var update in updates)
        {
            if (ImmutablePriorities.Contains(update.Priority))
            {
                throw new ArgumentException($"{update.Priority} is immutable.", nameof(updates));
            }

            if (update.Priority == RTL_FEATURE_CONFIGURATION_PRIORITY.UserPolicy &&
                !update.UserPolicyPriorityCompatible)
            {
                throw new ArgumentException("UserPolicy only supports EnabledState.", nameof(updates));
            }
        }

        ulong changeStamp = 0;
        return configurationType == RTL_FEATURE_CONFIGURATION_TYPE.Runtime
            ? Ntdll.RtlSetFeatureConfigurations(ref changeStamp, configurationType, updates, updates.Length)
            : SetBootConfigurationsInRegistry(updates);
    }

    private static int SetBootConfigurationsInRegistry(IEnumerable<RTL_FEATURE_CONFIGURATION_UPDATE> updates)
    {
        try
        {
            foreach (var update in updates)
            {
                var isUserPolicy = update.Priority == RTL_FEATURE_CONFIGURATION_PRIORITY.UserPolicy;
                var obfuscatedId = ObfuscationHelpers.ObfuscateFeatureId(update.FeatureId).ToString();
                var keyPath = isUserPolicy
                    ? @"SYSTEM\CurrentControlSet\Policies\Microsoft\FeatureManagement\Overrides"
                    : $@"SYSTEM\CurrentControlSet\Control\FeatureManagement\Overrides\{(int)update.Priority}\{obfuscatedId}";
                if (update.Operation == RTL_FEATURE_CONFIGURATION_OPERATION.ResetState)
                {
                    if (isUserPolicy)
                    {
                        using var key = Registry.LocalMachine.OpenSubKey(keyPath, writable: true);
                        key?.DeleteValue(obfuscatedId, throwOnMissingValue: false);
                    }
                    else
                    {
                        Registry.LocalMachine.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
                    }

                    continue;
                }

                using var overrideKey = Registry.LocalMachine.CreateSubKey(keyPath, writable: true);
                if (update.Operation.HasFlag(RTL_FEATURE_CONFIGURATION_OPERATION.FeatureState))
                {
                    if (isUserPolicy)
                    {
                        overrideKey.SetValue(obfuscatedId, (int)update.EnabledState);
                    }
                    else
                    {
                        overrideKey.SetValue("EnabledState", (int)update.EnabledState);
                        overrideKey.SetValue("EnabledStateOptions", (int)update.EnabledStateOptions);
                    }
                }

                if (!isUserPolicy && update.Operation.HasFlag(RTL_FEATURE_CONFIGURATION_OPERATION.VariantState))
                {
                    overrideKey.SetValue("Variant", (int)update.Variant);
                    overrideKey.SetValue("VariantPayload", (int)update.VariantPayload);
                    overrideKey.SetValue("VariantPayloadKind", (int)update.VariantPayloadKind);
                }
            }

            return 0;
        }
        catch (Exception exception)
        {
            return exception.HResult;
        }
    }
}
