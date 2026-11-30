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
using Amplitude.Helpers;
using Avalonia.Controls;
using Avalonia.Media;
using Amplitude.Models;
namespace Amplitude.ViewModels;

public sealed class MixerChannelViewModel(string name, string icon, int maximum, Func<int> volume, Action<int> setVolume,
    Func<bool> muted, Action<bool> setMuted, Func<string> reason) : ViewModelBase
{
    public string Name { get; } = name;
    public Geometry? IconGeometry { get; } = Avalonia.Application.Current?.FindResource(icon) as Geometry;
    public int Maximum { get; } = maximum;
    public int Volume { get => volume(); set => setVolume(value); }
    public bool Muted { get => muted(); set => setMuted(value); }
    public string Reason => reason();
    public double RouteOpacity => string.IsNullOrEmpty(Reason) ? 1 : .4;
    public double Level { get; private set; }
    public double Peak { get; private set; }
    private long peakUntil;
    public void Update(float value, long now)
    {
        double display = Math.Max(LevelMeterDisplay(value), LevelMeterDisplay(Level) - .05);
        double next = display <= 0 ? 0 : Math.Pow(10, (display * 60 - 60) / 20);
        if (Math.Abs(next - Level) > .00001) { Level = next; OnPropertyChanged(nameof(Level)); }
        if (Level >= Peak || now >= peakUntil)
        {
            Peak = Level; peakUntil = now + 1000; OnPropertyChanged(nameof(Peak));
        }
    }
    private static double LevelMeterDisplay(double value) => Controls.LevelMeter.Display(value);
    public void Refresh()
    {
        OnPropertyChanged(nameof(Volume)); OnPropertyChanged(nameof(Muted)); OnPropertyChanged(nameof(Reason)); OnPropertyChanged(nameof(RouteOpacity));
    }
}
