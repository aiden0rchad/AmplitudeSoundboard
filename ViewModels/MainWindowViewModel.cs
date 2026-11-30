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
using Amplitude.Models;
using Avalonia.Media;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using Splat;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Amplitude.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    public Config Config => ConfigManager.Config;
    public string DiscordOutputDevice { get => Config.DiscordOutputDevice; set { if (value != null) Config.DiscordOutputDevice = value; } }
    public string MonitorOutputDevice { get => Config.MonitorOutputDevice; set { if (value != null) Config.MonitorOutputDevice = value; } }
    public string MicInputDevice { get => string.IsNullOrEmpty(Config.MicInputDevice) ? ISoundEngine.DEFAULT_DEVICE_NAME : Config.MicInputDevice; set { if (value != null) Config.MicInputDevice = value; } }
    public IKeyboardHook KeyboardHook => Locator.Current.GetService<IKeyboardHook>()!;
    private Config subscribedConfig;
    private readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer meterTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly DispatcherTimer toastTimer = new() { Interval = TimeSpan.FromSeconds(4) };
    private readonly List<SoundPadViewModel> allPads = [];
    private readonly SoundPadViewModel addPad;
    private bool disposed;
    public bool WindowVisible { get; set; }
    public ObservableCollection<SoundPadViewModel> Pads { get; } = [];
    public ObservableCollection<MixerChannelViewModel> Channels { get; } = [];
    public MixerChannelViewModel Mic => Channels[0];
    public MixerChannelViewModel Sounds => Channels[1];
    public MixerChannelViewModel Discord => Channels[2];
    public MixerChannelViewModel Monitor => Channels[3];
    public string[] ChannelModes { get; } = ["Input 1 (left)", "Input 2 (right)", "Stereo"];
    public string[] PadSizes { get; } = ["S", "M", "L"];
    public string[] Palette => PadColors.Palette;
    public List<ColorSwatchViewModel> Swatches { get; } = [];
    public bool RecordingHotkey => recordingClip || recordingStop;
    public int ClipCount => allPads.Count;
    public bool Empty => allPads.Count == 0;
    public bool HasSounds => !Empty;
    public double PadWidth => Config.PadSize switch { 0 => 116, 2 => 176, _ => 144 };
    public double PadHeight => Config.PadSize switch { 0 => 96, 2 => 140, _ => 116 };
    public string AcceptedFiles => string.Join(" · ", BrowseIO.AudioFileExtensions.Select(x => x.ToUpperInvariant()));
    private bool mixerVisible;
    public bool MixerVisible { get => mixerVisible; set { if (mixerVisible == value) return; mixerVisible = value; OnPropertyChanged(); OnPropertyChanged(nameof(BoardVisible)); } }
    public bool BoardVisible => !MixerVisible;
    public void ShowBoard() => MixerVisible = false;
    public void ShowMixer() => MixerVisible = true;
    private string search = "";
    public string Search { get => search; set { if (search == value) return; search = value ?? ""; OnPropertyChanged(); FilterPads(); } }
    private string overlay = "";
    public bool OverlayVisible => overlay.Length > 0;
    public bool MainEnabled => !OverlayVisible;
    public bool PadSmall => Config.PadSize == 0;
    public bool PadMedium => Config.PadSize == 1;
    public bool PadLarge => Config.PadSize == 2;
    public void SmallPads() => Config.PadSize = 0;
    public void MediumPads() => Config.PadSize = 1;
    public void LargePads() => Config.PadSize = 2;
    public bool EditVisible => overlay == "edit";
    public bool SettingsVisible => overlay == "settings";
    public bool SetupVisible => overlay == "setup";
    private SoundClip? editClip;
    public SoundClip? EditClip => editClip;
    public string EditAudioPath => EditClip?.AudioFilePath is { } path && path.Length > 48 ? path[..21] + "…" + path[^26..] : EditClip?.AudioFilePath ?? "";
    public string EditHotkey => recordingClip ? "Press keys… (Esc cancels)" : HotkeyDisplay.Format(EditClip?.Hotkey) is { Length: > 0 } key ? key : "None";
    public string StopHotkeyChip => string.IsNullOrEmpty(StopHotkey) ? "None" : StopHotkey;
    public string StopHotkey => recordingStop ? "Press keys… (Esc cancels)" : HotkeyDisplay.Format(Config.GlobalKillAudioHotkey);
    private bool recordingClip, recordingStop, deleteArmed;
    public string DeleteLabel => deleteArmed ? "Click again to delete" : "Delete";
    public string VoiceMuteLabel => Config.MicMuted ? "Voice muted" : "Mute my voice";
    public bool HotkeysUnavailable => !KeyboardHook.HotkeysAvailable;
    public string HotkeyStatus => KeyboardHook.HotkeysAvailable ? "Enabled" : "Needs Accessibility permission";
    public string About => $"Amplitude Soundboard {AmplitudeSoundboard.App.VERSION} · GPLv3 · original app by dan0v · this build has telemetry and update checks removed";
    public PlayingClip? Latest => SoundEngine.CurrentlyPlaying.LastOrDefault();
    public bool HasPlaying => Latest != null;
    public bool NothingPlaying => !HasPlaying;
    public string MorePlaying => SoundEngine.CurrentlyPlaying.Count > 1 ? $"+{SoundEngine.CurrentlyPlaying.Count - 1} more" : "";
    public string StatusText => SoundEngine.DiscordStatus == DiscordRouteStatus.Active ? SoundEngine.MicActive ? "● Live in Discord" : "● Sounds → Discord" : "● Set up Discord";
    public IBrush StatusBrush => Brush.Parse(SoundEngine.DiscordStatus == DiscordRouteStatus.Active ? SoundEngine.MicActive ? "#3DDC97" : "#4FA3FF" : "#FFB547");
    public string RouteText => SoundEngine.DiscordStatus switch { DiscordRouteStatus.Active => $"Sending to {Config.DiscordOutputDevice}", DiscordRouteStatus.DeviceMissing => "Device not found", _ => "Not set up" };
    public bool MissingBlackHole => !SoundEngine.IsBlackHoleInstalled;
    public bool HasMicError => !string.IsNullOrEmpty(SoundEngine.MicError);
    public string Step1 => SoundEngine.IsBlackHoleInstalled ? "✓" : "1";
    public bool BlackHoleRouted => SoundEngine.DiscordStatus == DiscordRouteStatus.Active && Config.DiscordOutputDevice.Contains("BlackHole", StringComparison.OrdinalIgnoreCase);
    public string Step2 => BlackHoleRouted ? "✓" : "2";
    public string Step3 => SoundEngine.MicActive ? "✓" : "3";
    public string Step4 => Config.DiscordSetupAcknowledged ? "✓" : "4";
    private string toast = "";
    public string Toast { get => toast; private set { toast = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasToast)); } }
    public bool HasToast => Toast.Length > 0;
    private bool dragOver;
    public bool DragOver { get => dragOver; set { dragOver = value; OnPropertyChanged(); } }

    public MainWindowViewModel()
    {
        foreach (string color in Palette) Swatches.Add(new(color, this));
        subscribedConfig = Config;
        addPad = new(new SoundClip(), this, true);
        Channels.Add(new("Mic", "MicIcon", 200, () => Config.MicVolume, v => Config.MicVolume = v, () => Config.MicMuted, v => Config.MicMuted = v,
            () => !Config.MicEnabled ? "Microphone is off" : !SoundEngine.MicActive ? "Microphone is inactive" : ""));
        Channels.Add(new("Sounds", "SpeakerIcon", 150, () => Config.SoundsToDiscordVolume, v => Config.SoundsToDiscordVolume = v, () => Config.SoundsToDiscordMuted, v => Config.SoundsToDiscordMuted = v,
            () => SoundEngine.DiscordStatus != DiscordRouteStatus.Active ? "Set up Discord output" : ""));
        Channels.Add(new("Discord", "SpeakerIcon", 150, () => Config.MasterVolume, v => Config.MasterVolume = v, () => Config.MasterMuted, v => Config.MasterMuted = v,
            () => SoundEngine.DiscordStatus != DiscordRouteStatus.Active ? "Set up Discord output" : ""));
        Channels.Add(new("You hear", "HeadphonesIcon", 150, () => Config.MonitorVolume, v => Config.MonitorVolume = v, () => Config.MonitorMuted, v => Config.MonitorMuted = v,
            () => !Config.MonitorEnabled ? "Monitoring is off" : !SoundEngine.MonitorActive ? "Monitor route is inactive" : ""));
        subscribedConfig.PropertyChanged += ConfigChanged;
        ConfigManager.PropertyChanged += ConfigReplaced;
        SoundClipManager.PropertyChanged += ClipsChanged;
        SoundEngine.PropertyChanged += StatusChanged;
        KeyboardHook.PropertyChanged += StatusChanged;
        SoundEngine.CurrentlyPlaying.CollectionChanged += PlayingChanged;
        saveTimer.Tick += SaveTick;
        meterTimer.Tick += MeterTick;
        toastTimer.Tick += ToastTick;
        meterTimer.Start();
        RebuildPads();
    }
    public void OnOpened()
    {
        WindowVisible = true;
        if (string.IsNullOrEmpty(Config.DiscordOutputDevice) || !Config.DiscordSetupAcknowledged) OpenSetup();
    }
    private void UI(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess()) action(); else Dispatcher.UIThread.Post(() => { if (!disposed) action(); });
    }
    private void ConfigReplaced(object? sender, PropertyChangedEventArgs e) => UI(() =>
    {
        if (e.PropertyName != nameof(ConfigManager.Config) || ReferenceEquals(subscribedConfig, Config)) return;
        subscribedConfig.PropertyChanged -= ConfigChanged;
        subscribedConfig = Config;
        subscribedConfig.PropertyChanged += ConfigChanged;
        OnPropertyChanged(nameof(Config)); RefreshStatus(); FilterPads();
        foreach (var pad in allPads) pad.Resize();
        addPad.Resize();
    });
    private void ConfigChanged(object? sender, PropertyChangedEventArgs e) => UI(() =>
    {
        saveTimer.Stop(); saveTimer.Start();
        if (e.PropertyName == nameof(Config.PadSize))
        {
            OnPropertyChanged(nameof(PadSmall)); OnPropertyChanged(nameof(PadMedium)); OnPropertyChanged(nameof(PadLarge));
            OnPropertyChanged(nameof(PadWidth)); OnPropertyChanged(nameof(PadHeight));
            foreach (var pad in allPads) pad.Resize();
            addPad.Resize();
        }
        if (e.PropertyName == nameof(Config.BoardOrder)) FilterPads();
        if (e.PropertyName == nameof(Config.GlobalKillAudioHotkey)) { recordingStop = false; OnPropertyChanged(nameof(StopHotkey)); OnPropertyChanged(nameof(StopHotkeyChip)); }
        OnPropertyChanged(nameof(VoiceMuteLabel)); RefreshStatus();
    });
    private void SaveTick(object? sender, EventArgs e)
    {
        saveTimer.Stop();
        ConfigManager.SaveAndOverwriteConfig(Config);

    }
    private void ToastTick(object? sender, EventArgs e) { toastTimer.Stop(); Toast = ""; }
    private void ClipsChanged(object? sender, PropertyChangedEventArgs e) { if (e.PropertyName == nameof(SoundClipManager.SoundClips)) UI(RebuildPads); }
    private void RebuildPads()
    {
        foreach (var pad in allPads) pad.Dispose();
        allPads.Clear();
        foreach (var clip in SoundClipManager.SoundClips.Values) allPads.Add(new(clip, this));
        FilterPads(); OnPropertyChanged(nameof(ClipCount)); OnPropertyChanged(nameof(Empty)); OnPropertyChanged(nameof(HasSounds));
    }
    private void FilterPads()
    {
        Pads.Clear();
        var byId = allPads.ToDictionary(p => p.Clip.Id);
        foreach (string id in Config.BoardOrder)
            if (byId.Remove(id, out var pad) && pad.Clip.Name.Contains(Search.Trim(), StringComparison.OrdinalIgnoreCase)) Pads.Add(pad);
        foreach (var pad in byId.Values.OrderBy(p => p.Clip.Name))
            if (pad.Clip.Name.Contains(Search.Trim(), StringComparison.OrdinalIgnoreCase)) Pads.Add(pad);
        Pads.Add(addPad);
    }
    private void PlayingChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Latest)); OnPropertyChanged(nameof(HasPlaying)); OnPropertyChanged(nameof(NothingPlaying)); OnPropertyChanged(nameof(MorePlaying));
        UpdatePads();
    }
    private void MeterTick(object? sender, EventArgs e)
    {
        if (!WindowVisible) return;
        var levels = SoundEngine.GetLevels(); long now = Environment.TickCount64;
        Mic.Update(levels.Mic, now); Sounds.Update(levels.SoundsToDiscord, now); Discord.Update(levels.DiscordMaster, now); Monitor.Update(levels.Monitor, now);
        UpdatePads();
    }
    private void UpdatePads()
    {
        foreach (var pad in allPads)
        {
            PlayingClip? newest = null;
            for (int i = SoundEngine.CurrentlyPlaying.Count - 1; i >= 0; i--)
                if (SoundEngine.CurrentlyPlaying[i].SoundClipId == pad.Clip.Id) { newest = SoundEngine.CurrentlyPlaying[i]; break; }
            pad.Update(newest);
        }
    }
    private void StatusChanged(object? sender, PropertyChangedEventArgs e) => UI(RefreshStatus);
    private void RefreshStatus()
    {
        OnPropertyChanged(nameof(DiscordOutputDevice)); OnPropertyChanged(nameof(MonitorOutputDevice)); OnPropertyChanged(nameof(MicInputDevice));
        OnPropertyChanged(nameof(StatusText)); OnPropertyChanged(nameof(StatusBrush)); OnPropertyChanged(nameof(RouteText));
        OnPropertyChanged(nameof(MissingBlackHole)); OnPropertyChanged(nameof(HasMicError));
        OnPropertyChanged(nameof(Step1)); OnPropertyChanged(nameof(Step2)); OnPropertyChanged(nameof(Step3)); OnPropertyChanged(nameof(Step4));
        OnPropertyChanged(nameof(HotkeysUnavailable)); OnPropertyChanged(nameof(HotkeyStatus));
        foreach (var channel in Channels) channel.Refresh();
    }
    public void StopAll() => SoundEngine.Reset();
    public void EnableHotkeys() { KeyboardHook.StartHotkeys(true); RefreshStatus(); }
    public void OpenSettings() => SetOverlay("settings");
    public void OpenSetup() => SetOverlay("setup");
    private void SetOverlay(string value)
    {
        overlay = value;
        OnPropertyChanged(nameof(MainEnabled));
        OnPropertyChanged(nameof(OverlayVisible)); OnPropertyChanged(nameof(EditVisible)); OnPropertyChanged(nameof(SettingsVisible)); OnPropertyChanged(nameof(SetupVisible));
    }
    public void CloseOverlay()
    {
        KeyboardHook.CancelRecording();
        recordingClip = recordingStop = false;
        if (editClip != null) editClip.PropertyChanged -= EditChanged;
        editClip = null; OnPropertyChanged(nameof(EditClip));
        SetOverlay("");
    }
    public void EditSound(SoundClip clip)
    {
        CloseOverlay();
        editClip = clip.ShallowCopy();
        editClip.Color = PadColors.Resolve(clip.Color, clip.Id);
        editClip.PropertyChanged += EditChanged;
        deleteArmed = false;
        OnPropertyChanged(nameof(EditClip)); OnPropertyChanged(nameof(EditAudioPath)); OnPropertyChanged(nameof(EditHotkey)); OnPropertyChanged(nameof(DeleteLabel));
        foreach (var swatch in Swatches) swatch.Refresh();
        SetOverlay("edit");
    }
    private void EditChanged(object? sender, PropertyChangedEventArgs e) => UI(() =>
    {
        if (e.PropertyName == nameof(SoundClip.AudioFilePath)) OnPropertyChanged(nameof(EditAudioPath));
        if (e.PropertyName == nameof(SoundClip.Hotkey)) { recordingClip = false; OnPropertyChanged(nameof(EditHotkey)); }
    });
    public void SelectColor(object? color) { if (EditClip != null && color is string value) { EditClip.Color = value; foreach (var swatch in Swatches) swatch.Refresh(); } }
    public void Preview() { if (EditClip != null) SoundEngine.Play(EditClip); }
    public void SaveEdit()
    {
        if (EditClip == null || string.IsNullOrWhiteSpace(EditClip.Name) || !BrowseIO.ValidAudioFile(EditClip.AudioFilePath, true)) return;
        SoundClipManager.SaveClip(EditClip.ShallowCopy()); CloseOverlay();
    }
    public void DeleteEdit()
    {
        if (!deleteArmed) { deleteArmed = true; OnPropertyChanged(nameof(DeleteLabel)); return; }
        if (EditClip != null) SoundClipManager.RemoveSoundClip(EditClip.Id);
        CloseOverlay();
    }
    public void RecordClipHotkey()
    {
        if (EditClip == null) return;
        KeyboardHook.CancelRecording();
        recordingClip = HotkeysManager.RecordSoundClipHotkey(EditClip);
        OnPropertyChanged(nameof(EditHotkey));
    }
    public void ClearClipHotkey() { KeyboardHook.CancelRecording(); if (EditClip != null) EditClip.Hotkey = ""; }
    public void RecordStopHotkey()
    {
        KeyboardHook.CancelRecording();
        recordingStop = HotkeysManager.RecordGlobalStopSoundHotkey(Config);
        OnPropertyChanged(nameof(StopHotkey)); OnPropertyChanged(nameof(StopHotkeyChip));
    }
    public void ClearStopHotkey() { KeyboardHook.CancelRecording(); Config.GlobalKillAudioHotkey = ""; }
    public async Task AddSounds()
    {
        try
        {
            var parent = WindowManager.MainWindow;
            if (parent != null) AddFiles(await BrowseIO.OpenFileBrowser(parent, BrowseIO.FileBrowserType.AUDIO, true) ?? []);
        }
        catch (Exception e) { WindowManager.ShowErrorString(e.Message); }
    }
    public void AddFiles(IEnumerable<string> paths)
    {
        int skipped = 0;
        foreach (string path in paths)
        {
            if (!BrowseIO.ValidAudioFile(path, false)) { skipped++; continue; }
            SoundClipManager.SaveClip(new SoundClip { Name = Path.GetFileNameWithoutExtension(path).Replace('_', ' ').Replace('-', ' ').Trim(),
                AudioFilePath = path, Volume = 100, Color = Palette[SoundClipManager.SoundClips.Count % Palette.Length] });
        }
        if (skipped > 0) { Toast = $"Skipped {skipped} unsupported files"; toastTimer.Stop(); toastTimer.Start(); }
    }
    public async Task ReplaceAudio()
    {
        try
        {
            var parent = WindowManager.MainWindow;
            if (parent == null) return;
            var files = await BrowseIO.OpenFileBrowser(parent, BrowseIO.FileBrowserType.AUDIO);
            if (EditClip != null && files is { Length: > 0 }) EditClip.AudioFilePath = files[0];
        }
        catch (Exception e) { WindowManager.ShowErrorString(e.Message); }
    }
    public void Duplicate(SoundClip clip)
    {
        SoundClipManager.SaveClip(new SoundClip { Name = clip.Name + " copy", AudioFilePath = clip.AudioFilePath, ImageFilePath = clip.ImageFilePath,
            Color = clip.Color, Volume = clip.Volume, LoopClip = clip.LoopClip, OutputProfileId = clip.OutputProfileId });
    }
    public void RefreshDevices() => SoundEngine.RefreshDevices();
    public void UseBlackHole()
    {
        var name = SoundEngine.OutputDeviceListWithoutGlobal.Where(n => n.Contains("BlackHole", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(n => n.Contains("2ch", StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
        if (name != null) Config.DiscordOutputDevice = name;
    }
    public async Task CopyInstallCommand()
    {
        try { if (WindowManager.MainWindow?.Clipboard is { } clipboard) await clipboard.SetTextAsync("brew install --cask blackhole-2ch"); }
        catch (Exception e) { WindowManager.ShowErrorString(e.Message); }
    }
    public void OpenBlackHolePage()
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://existential.audio/blackhole/") { UseShellExecute = true }); }
        catch (Exception e) { WindowManager.ShowErrorString(e.Message); }
    }
    public override void Dispose()
    {
        saveTimer.Stop(); meterTimer.Stop(); toastTimer.Stop();
        saveTimer.Tick -= SaveTick; meterTimer.Tick -= MeterTick; toastTimer.Tick -= ToastTick;
        CloseOverlay();
        ConfigManager.SaveAndOverwriteConfig(Config);
        disposed = true;
        subscribedConfig.PropertyChanged -= ConfigChanged;
        ConfigManager.PropertyChanged -= ConfigReplaced; SoundClipManager.PropertyChanged -= ClipsChanged;
        SoundEngine.PropertyChanged -= StatusChanged; KeyboardHook.PropertyChanged -= StatusChanged;
        SoundEngine.CurrentlyPlaying.CollectionChanged -= PlayingChanged;
        foreach (var pad in allPads) pad.Dispose();
    }
}
