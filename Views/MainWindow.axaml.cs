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

using Amplitude.Helpers;
using Amplitude.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Splat;
using System;

namespace Amplitude.Views;

public partial class MainWindow : Window
{
    public const string WindowId = "main-v2";
    public (double height, double width) WindowSize = (740, 1120);
    public MainWindow()
    {
        InitializeComponent();
#if MacOS
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaTitleBarHeightHint = 52;
#endif
        Opened += (_, _) => (DataContext as MainWindowViewModel)?.OnOpened();
        PropertyChanged += WindowPropertyChanged;
        PositionChanged += (_, _) => Locator.Current.GetService<WindowManager>()!.WindowSizesOrPositionsChanged();
    }
    private void WindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && DataContext is MainWindowViewModel vm) vm.WindowVisible = IsVisible;
        if (e.Property == BoundsProperty)
        {
            Classes.Set("compact", Bounds.Width < 1060);
            WindowSize = (Bounds.Height, Bounds.Width);
            Locator.Current.GetService<WindowManager>()!.WindowSizesOrPositionsChanged();
        }
    }
    private void TitleBarPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.Source is Visual visual)
        {
            foreach (var ancestor in visual.GetSelfAndVisualAncestors())
                if (ancestor is Button or ToggleButton or TextBox or ComboBox) return;
        }
        BeginMoveDrag(e);
    }
    private void WindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && DataContext is MainWindowViewModel vm && !vm.RecordingHotkey)
        {
            vm.CloseOverlay(); e.Handled = true;
        }
    }
    protected override void OnClosed(EventArgs e)
    {
        (DataContext as MainWindowViewModel)?.Dispose();
        Locator.Current.GetService<ISoundEngine>()!.Dispose();
        Locator.Current.GetService<IKeyboardHook>()!.Dispose();
        base.OnClosed(e);
    }
}
