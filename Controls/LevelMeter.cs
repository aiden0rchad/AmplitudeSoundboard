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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
namespace Amplitude.Controls;

public sealed class LevelMeter : Control
{
    public static readonly StyledProperty<double> LevelProperty = AvaloniaProperty.Register<LevelMeter, double>(nameof(Level));
    public static readonly StyledProperty<double> PeakProperty = AvaloniaProperty.Register<LevelMeter, double>(nameof(Peak));
    public static readonly StyledProperty<Orientation> OrientationProperty = AvaloniaProperty.Register<LevelMeter, Orientation>(nameof(Orientation));
    public double Level { get => GetValue(LevelProperty); set => SetValue(LevelProperty, value); }
    public double Peak { get => GetValue(PeakProperty); set => SetValue(PeakProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    private static readonly IBrush Track = Brush.Parse("#262B38");
    private readonly LinearGradientBrush gradient = new()
    {
        GradientStops = [new(Color.Parse("#3DDC97"), 0), new(Color.Parse("#FFD166"), .7), new(Color.Parse("#FF5C6C"), .9)]
    };
    static LevelMeter() => AffectsRender<LevelMeter>(LevelProperty, PeakProperty, OrientationProperty);
    public static double Display(double level) => level <= 0 ? 0 : Math.Clamp((20 * Math.Log10(level) + 60) / 60, 0, 1);
    public override void Render(DrawingContext context)
    {
        var rect = new Rect(Bounds.Size);
        bool vertical = Orientation == Orientation.Vertical;
        gradient.StartPoint = vertical ? new(0, 1, RelativeUnit.Relative) : new(0, 0, RelativeUnit.Relative);
        gradient.EndPoint = vertical ? new(0, 0, RelativeUnit.Relative) : new(1, 0, RelativeUnit.Relative);
        context.DrawRectangle(Track, null, rect, 4, 4);
        double value = Display(Level), peak = Display(Peak);
        var fill = vertical ? new Rect(0, rect.Height * (1 - value), rect.Width, rect.Height * value) : new Rect(0, 0, rect.Width * value, rect.Height);
        using (context.PushClip(fill)) context.DrawRectangle(gradient, null, rect, 4, 4);
        if (peak > 0)
        {
            var tick = vertical ? new Rect(0, Math.Clamp(rect.Height * (1 - peak), 0, Math.Max(0, rect.Height - 2)), rect.Width, 2)
                : new Rect(Math.Clamp(rect.Width * peak, 0, Math.Max(0, rect.Width - 2)), 0, 2, rect.Height);
            context.DrawRectangle(Brushes.White, null, tick);
        }
    }
}
