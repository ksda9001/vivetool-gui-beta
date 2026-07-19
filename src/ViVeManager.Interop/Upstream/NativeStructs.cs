/*
    ViVe - Windows feature configuration library
    Copyright (C) 2019-2023  @thebookisclosed

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.
*/

using System.Runtime.InteropServices;
using Albacore.ViVe.Exceptions;
using Albacore.ViVe.NativeEnums;

namespace Albacore.ViVe.NativeStructs;

[StructLayout(LayoutKind.Sequential)]
public struct RTL_FEATURE_CONFIGURATION
{
    public uint FeatureId;
    public uint CompactState;
    public uint VariantPayload;

    public RTL_FEATURE_CONFIGURATION_PRIORITY Priority
    {
        readonly get => (RTL_FEATURE_CONFIGURATION_PRIORITY)(CompactState & 0xF);
        set
        {
            if ((uint)value > 15)
            {
                throw new FeaturePropertyOverflowException(nameof(Priority), 15);
            }

            CompactState = (CompactState & 0xFFFFFFF0) | (uint)value;
        }
    }

    public RTL_FEATURE_ENABLED_STATE EnabledState
    {
        readonly get => (RTL_FEATURE_ENABLED_STATE)((CompactState & 0x30) >> 4);
        set
        {
            if ((uint)value > 2)
            {
                throw new FeaturePropertyOverflowException(nameof(EnabledState), 2);
            }

            CompactState = (CompactState & 0xFFFFFFCF) | ((uint)value << 4);
        }
    }

    public bool IsWexpConfiguration
    {
        readonly get => ((CompactState & 0x40) >> 6) == 1;
        set => CompactState = (CompactState & 0xFFFFFFBF) | ((value ? 1u : 0u) << 6);
    }

    public bool HasSubscriptions
    {
        readonly get => ((CompactState & 0x80) >> 7) == 1;
        set => CompactState = (CompactState & 0xFFFFFF7F) | ((value ? 1u : 0u) << 7);
    }

    public uint Variant
    {
        readonly get => (CompactState & 0x3F00) >> 8;
        set
        {
            if (value > 63)
            {
                throw new FeaturePropertyOverflowException(nameof(Variant), 63);
            }

            CompactState = (CompactState & 0xFFFFC0FF) | (value << 8);
        }
    }

    public RTL_FEATURE_VARIANT_PAYLOAD_KIND VariantPayloadKind
    {
        readonly get => (RTL_FEATURE_VARIANT_PAYLOAD_KIND)((CompactState & 0xC000) >> 14);
        set
        {
            if ((uint)value > 3)
            {
                throw new FeaturePropertyOverflowException(nameof(VariantPayloadKind), 3);
            }

            CompactState = (CompactState & 0xFFFF3FFF) | ((uint)value << 14);
        }
    }
}

[StructLayout(LayoutKind.Sequential)]
public struct RTL_FEATURE_CONFIGURATION_UPDATE
{
    public uint FeatureId;
    private RTL_FEATURE_CONFIGURATION_PRIORITY priority;
    private RTL_FEATURE_ENABLED_STATE enabledState;
    private RTL_FEATURE_ENABLED_STATE_OPTIONS enabledStateOptions;
    private uint variant;
    private RTL_FEATURE_VARIANT_PAYLOAD_KIND variantPayloadKind;
    public uint VariantPayload;
    private RTL_FEATURE_CONFIGURATION_OPERATION operation;

    public RTL_FEATURE_CONFIGURATION_PRIORITY Priority
    {
        readonly get => priority;
        set
        {
            if ((uint)value > 15)
            {
                throw new FeaturePropertyOverflowException(nameof(Priority), 15);
            }

            priority = value;
        }
    }

    public RTL_FEATURE_ENABLED_STATE EnabledState
    {
        readonly get => enabledState;
        set
        {
            if ((uint)value > 2)
            {
                throw new FeaturePropertyOverflowException(nameof(EnabledState), 2);
            }

            enabledState = value;
        }
    }

    public RTL_FEATURE_ENABLED_STATE_OPTIONS EnabledStateOptions
    {
        readonly get => enabledStateOptions;
        set
        {
            if ((uint)value > 1)
            {
                throw new FeaturePropertyOverflowException(nameof(EnabledStateOptions), 1);
            }

            enabledStateOptions = value;
        }
    }

    public uint Variant
    {
        readonly get => variant;
        set
        {
            if (value > 63)
            {
                throw new FeaturePropertyOverflowException(nameof(Variant), 63);
            }

            variant = value;
        }
    }

    public RTL_FEATURE_VARIANT_PAYLOAD_KIND VariantPayloadKind
    {
        readonly get => variantPayloadKind;
        set
        {
            if ((uint)value > 3)
            {
                throw new FeaturePropertyOverflowException(nameof(VariantPayloadKind), 3);
            }

            variantPayloadKind = value;
        }
    }

    public RTL_FEATURE_CONFIGURATION_OPERATION Operation
    {
        readonly get => operation;
        set
        {
            if ((uint)value > 4)
            {
                throw new FeaturePropertyOverflowException(nameof(Operation), 4);
            }

            operation = value;
        }
    }

    public readonly bool UserPolicyPriorityCompatible =>
        EnabledStateOptions == RTL_FEATURE_ENABLED_STATE_OPTIONS.None &&
        variant == 0 && variantPayloadKind == RTL_FEATURE_VARIANT_PAYLOAD_KIND.None && VariantPayload == 0;
}
