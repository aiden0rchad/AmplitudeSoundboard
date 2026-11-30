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
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Amplitude.Helpers;
using Amplitude.ViewModels;
namespace Amplitude.Views;
public partial class SoundboardView : UserControl
{
    public SoundboardView()
    {
        InitializeComponent();
        DropTarget.AddHandler(DragDrop.DragOverEvent, DragOver);
        DropTarget.AddHandler(DragDrop.DragLeaveEvent, DragLeave);
        DropTarget.AddHandler(DragDrop.DropEvent, DropFiles);
    }
    private void DragOver(object? sender, DragEventArgs e)
    {
        var paths = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray() ?? [];
        bool valid = paths.Any(p => BrowseIO.ValidAudioFile(p, false));
        e.DragEffects = paths.Length > 0 ? DragDropEffects.Copy : DragDropEffects.None;
        if (DataContext is MainWindowViewModel vm) vm.DragOver = valid;
        e.Handled = true;
    }
    private void DragLeave(object? sender, DragEventArgs e) { if (DataContext is MainWindowViewModel vm) vm.DragOver = false; }
    private void DropFiles(object? sender, DragEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.DragOver = false;
        vm.AddFiles(e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>() ?? []);
        e.Handled = true;
    }
}
