/*
    ViVe - Windows feature configuration library
    Copyright (C) 2019-2023  @thebookisclosed

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.
*/

namespace Albacore.ViVe.Exceptions;

public sealed class FeaturePropertyOverflowException(string propertyName, int maximumValue)
    : Exception($"{propertyName} must not be higher than {maximumValue}.");
