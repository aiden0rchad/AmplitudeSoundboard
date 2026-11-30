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
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Amplitude.Helpers;
using Amplitude.Models;
namespace Amplitude.ViewModels;

public sealed class SoundPadViewModel : ViewModelBase
{
    private readonly MainWindowViewModel owner;
    public SoundClip Clip { get; }
    public bool IsAdd { get; }
    public bool IsSound => !IsAdd;
    public SoundPadViewModel? EditablePad => IsSound ? this : null;
    public System.Threading.Tasks.Task AddSounds() => owner.AddSounds();
    public string Hotkey => HotkeyDisplay.Format(Clip.Hotkey);
    public bool HasHotkey => Hotkey.Length > 0;
    public string Color => PadColors.Resolve(Clip.Color, Clip.Id);
    public IBrush Background { get; }
    public IBrush NameBrush { get; }
    public Bitmap? Image { get; }
    public bool HasImage => Image != null;
    public double PadWidth => owner.PadWidth;
    public double PadHeight => owner.PadHeight;
    public double HotkeyMaxWidth => Math.Max(0, PadWidth - 64);
    public double ProgressWidth => Progress * PadWidth;
    public double Progress { get; private set; }
    public bool IsPlaying { get; private set; }
    public Thickness PlayingBorder => new(IsPlaying ? 3 : 0);
    public BoxShadows Shadow => BoxShadows.Parse(IsPlaying ? $"0 0 20 1 {Color}" : "0 4 12 0 #40000000");
    public SoundPadViewModel(SoundClip clip, MainWindowViewModel owner, bool isAdd = false)
    {
        Clip = clip; this.owner = owner; IsAdd = isAdd;
        var color = Avalonia.Media.Color.Parse(Color);
        var lighter = Avalonia.Media.Color.FromRgb((byte)Math.Min(255, color.R + 20), (byte)Math.Min(255, color.G + 20), (byte)Math.Min(255, color.B + 20));
        Background = new LinearGradientBrush { StartPoint = new(0, 0, RelativeUnit.Relative), EndPoint = new(0, 1, RelativeUnit.Relative), GradientStops = [new(lighter, 0), new(color, 1)] };
        NameBrush = .2126 * color.R + .7152 * color.G + .0722 * color.B > 160 ? Brush.Parse("#1A1300") : Brushes.White;
        if (BrowseIO.ValidImage(clip.ImageFilePath, false))
        {
            try { using var stream = System.IO.File.OpenRead(clip.ImageFilePath); Image = Bitmap.DecodeToWidth(stream, 400); NameBrush = Brushes.White; }
            catch (Exception e) { WindowManager.ShowErrorString(e.Message); }
        }
    }
    public void Play() => SoundEngine.Play(Clip);
    public void Edit() => owner.EditSound(Clip);
    public void SetHotkey() { Edit(); owner.RecordClipHotkey(); }
    public void Duplicate() => owner.Duplicate(Clip);
    public void Remove() => SoundClipManager.RemoveSoundClip(Clip.Id);
    public void Resize() { OnPropertyChanged(nameof(PadWidth)); OnPropertyChanged(nameof(PadHeight)); OnPropertyChanged(nameof(HotkeyMaxWidth)); OnPropertyChanged(nameof(ProgressWidth)); }
    public void Update(PlayingClip? playing)
    {
        bool active = playing != null;
        if (active != IsPlaying)
        {
            IsPlaying = active; OnPropertyChanged(nameof(IsPlaying)); OnPropertyChanged(nameof(PlayingBorder)); OnPropertyChanged(nameof(Shadow));
        }
        double progress = playing?.ProgressPct ?? 0;
        if (progress != Progress) { Progress = progress; OnPropertyChanged(nameof(ProgressWidth)); }
    }
    public override void Dispose() => Image?.Dispose();
}
