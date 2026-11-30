/*
    AmplitudeSoundboard
    Copyright (C) 2021-2026 dan0v
    https://git.dan0v.com/AmplitudeSoundboard

    This file is part of AmplitudeSoundboard.

    AmplitudeSoundboard is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    AmplitudeSoundboard is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with AmplitudeSoundboard.  If not, see <https://www.gnu.org/licenses/>.
*/

using System;
namespace Amplitude.Helpers;

public static class PadColors
{
    public static readonly string[] Palette = ["#FF6B6B", "#FF9F43", "#FFD166", "#7BD88F", "#3DD6C6", "#4FA3FF", "#7C5CFF", "#C77DFF", "#FF7AC6", "#8B93A7"];
    public static string Resolve(string? color, string? id)
    {
        if (color is { Length: 7 } && color[0] == '#' && uint.TryParse(color.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out _)) return color;
        uint hash = 2166136261;
        foreach (char c in id ?? "") hash = unchecked((hash ^ c) * 16777619);
        return Palette[hash % Palette.Length];
    }
}
