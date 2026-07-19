/*
    ViVe - Windows feature configuration library
    Copyright (C) 2019-2023  @thebookisclosed

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.
*/

namespace Albacore.ViVe;

public static class ObfuscationHelpers
{
    private static uint SwapBytes(uint value)
    {
        value = (value >> 16) | (value << 16);
        return ((value & 0xFF00FF00) >> 8) | ((value & 0x00FF00FF) << 8);
    }

    private static uint RotateRight32(uint value, int shift) =>
        (value >> shift) | (value << (32 - shift));

    public static uint ObfuscateFeatureId(uint featureId) =>
        RotateRight32(SwapBytes(featureId ^ 0x74161A4E) ^ 0x8FB23D4F, -1) ^ 0x833EA8FF;

    public static uint DeobfuscateFeatureId(uint featureId) =>
        SwapBytes(RotateRight32(featureId ^ 0x833EA8FF, 1) ^ 0x8FB23D4F) ^ 0x74161A4E;
}
