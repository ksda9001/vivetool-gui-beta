/*
    ViVe - Windows feature configuration library
    Copyright (C) 2019-2023  @thebookisclosed

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.
*/

using System.Runtime.InteropServices;
using Albacore.ViVe.NativeEnums;
using Albacore.ViVe.NativeStructs;

namespace Albacore.ViVe.NativeMethods;

public static class Ntdll
{
    [DllImport("ntdll.dll", ExactSpelling = true)]
    public static extern unsafe int RtlQueryAllFeatureConfigurations(
        RTL_FEATURE_CONFIGURATION_TYPE featureConfigurationType,
        ulong* changeStamp,
        RTL_FEATURE_CONFIGURATION* featureConfigurations,
        out int featureConfigurationCount);

    [DllImport("ntdll.dll", ExactSpelling = true)]
    public static extern int RtlQueryFeatureConfiguration(
        uint featureId,
        RTL_FEATURE_CONFIGURATION_TYPE featureConfigurationType,
        ref ulong changeStamp,
        out RTL_FEATURE_CONFIGURATION featureConfiguration);

    [DllImport("ntdll.dll", ExactSpelling = true)]
    public static extern int RtlSetFeatureConfigurations(
        ref ulong previousChangeStamp,
        RTL_FEATURE_CONFIGURATION_TYPE featureConfigurationType,
        RTL_FEATURE_CONFIGURATION_UPDATE[] featureConfigurations,
        int featureConfigurationCount);
}
