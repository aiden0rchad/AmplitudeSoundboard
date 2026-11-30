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

using Amplitude.Models;
using Avalonia.Threading;
using ManagedBass;
using ManagedBass.Mix;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Amplitude.Helpers;

public sealed class MSoundEngine : ISoundEngine
{
    public const int SAMPLE_RATE = 48000;
    private readonly Lazy<ConfigManager> configManager;
    private readonly Lazy<WindowManager> windowManager;
    private readonly object bass_lock = new();
    private readonly Dictionary<int, int> routes = [];
    private readonly HashSet<int> initializedDevices = [];
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly RecordProcedure recordProcedure;
    private readonly float[] recordBuffer = new float[48000];
    private Config? config;
    private int discordBus, soundsSub, monitorBus, recording;
    private volatile int micPush, micChannelMode;
    private int discordDevice = -2, monitorDevice = -2;
    private bool recordInitialized, pluginsLoaded;
    private volatile bool disposed;
    private volatile float micPeak;
    private MixerLevels lastLevels;
    private readonly Dictionary<string, int> inputs = [];
    public ObservableCollection<PlayingClip> CurrentlyPlaying { get; } = [];
    public ObservableCollection<SoundClip> Queued { get; } = [];
    public List<string> OutputDeviceListWithoutGlobal { get; private set; } = [ISoundEngine.DEFAULT_DEVICE_NAME];
    public List<string> OutputDeviceListWithGlobal => [ISoundEngine.GLOBAL_DEFAULT_DEVICE_NAME, .. OutputDeviceListWithoutGlobal];
    public List<string> InputDeviceList { get; private set; } = [ISoundEngine.DEFAULT_DEVICE_NAME];
    public bool IsBlackHoleInstalled => OutputDeviceListWithoutGlobal.Any(IsBlackHole);
    public DiscordRouteStatus DiscordStatus { get; private set; }
    public string? MicError { get; private set; }
    public bool MicActive => recording != 0;
    public bool MonitorActive => monitorBus != 0;
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Notify(string name) => PropertyChanged?.Invoke(this, new(name));

    public MSoundEngine(Lazy<ConfigManager> configManager, Lazy<WindowManager> windowManager)
    {
        this.configManager = configManager;
        this.windowManager = windowManager;
        recordProcedure = RecordData;
        timer.Tick += Tick;
        timer.Start();
    }

    private static bool IsBlackHole(string name) => name.Contains("BlackHole", StringComparison.OrdinalIgnoreCase);
    private void OnUI(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess()) action();
        else Dispatcher.UIThread.Post(() => { if (!disposed) action(); });
    }

    public void RefreshDevices() => OnUI(() =>
    {
        lock (bass_lock)
        {
            var names = new List<string> { ISoundEngine.DEFAULT_DEVICE_NAME };
            for (int i = 1; Bass.GetDeviceInfo(i, out DeviceInfo info); i++)
            {
                if (!info.IsEnabled) continue;
                names.Add(info.Name);
            }
            OutputDeviceListWithoutGlobal = names;
            inputs.Clear();
            for (int i = 0; Bass.RecordGetDeviceInfo(i, out DeviceInfo info); i++)
                if (info.IsEnabled) inputs.TryAdd(info.Name, i);
            InputDeviceList = [ISoundEngine.DEFAULT_DEVICE_NAME, .. inputs.Keys];
            if (config == null)
            {
                configManager.Value.PropertyChanged += ConfigReplaced;
                SubscribeConfig();
            }
            if (string.IsNullOrEmpty(config!.DiscordOutputDevice))
            {
                var blackHole = names.Where(IsBlackHole).OrderByDescending(n => n.Contains("2ch", StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
                if (blackHole != null)
                {
                    config.DiscordOutputDevice = blackHole;
                    configManager.Value.SaveAndOverwriteConfig(config);
                }
            }
            RebuildDiscord();
            RebuildMonitor();
        }
        Notify(nameof(OutputDeviceListWithoutGlobal));
        Notify(nameof(OutputDeviceListWithGlobal));
        Notify(nameof(InputDeviceList));
        Notify(nameof(IsBlackHoleInstalled));
    });

    private void ConfigReplaced(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ConfigManager.Config) || ReferenceEquals(config, configManager.Value.Config)) return;
        OnUI(() =>
        {
            lock (bass_lock)
            {
                SubscribeConfig();
                RebuildDiscord();
                RebuildMonitor();
            }
        });
    }

    private void SubscribeConfig()
    {
        if (config != null) config.PropertyChanged -= ConfigChanged;
        config = configManager.Value.Config;
        micChannelMode = config.MicChannelMode;
        config.PropertyChanged += ConfigChanged;
    }

    private void ConfigChanged(object? sender, PropertyChangedEventArgs e) => OnUI(() =>
    {
        lock (bass_lock)
        {
            switch (e.PropertyName)
            {
                case nameof(Config.DiscordOutputDevice): RebuildDiscord(); RebuildMonitor(); break;
                case nameof(Config.MonitorOutputDevice):
                case nameof(Config.MonitorEnabled): RebuildMonitor(); break;
                case nameof(Config.MicChannelMode): micChannelMode = config!.MicChannelMode; break;
                case nameof(Config.MicInputDevice):
                case nameof(Config.MicEnabled): StopMic(); StartMic(); break;
            }
            ApplyGains();
        }
    });

    private int? ResolveOutput(string name)
    {
        if (name == ISoundEngine.DEFAULT_DEVICE_NAME || name == ISoundEngine.GLOBAL_DEFAULT_DEVICE_NAME || name == "System default")
        {
            for (int i = 1; Bass.GetDeviceInfo(i, out DeviceInfo info); i++)
                if (info.IsEnabled && info.IsDefault) return i;
            return null;
        }
        for (int i = 1; Bass.GetDeviceInfo(i, out DeviceInfo info); i++)
            if (info.IsEnabled && info.Name == name) return i;
        return null;
    }

    private int CreateBus(int device)
    {
        if (!Bass.Init(device, SAMPLE_RATE) && Bass.LastError != Errors.Already) return 0;
        initializedDevices.Add(device);
        if (!pluginsLoaded)
        {
#if Windows
            string[] plugins = ["bassflac.dll", "bassopus.dll", "bass_aac.dll", "bassalac.dll"];
#elif MacOS
            string[] plugins = ["libbassflac.dylib", "libbassopus.dylib"];
#else
            string[] plugins = ["libbassflac.so", "libbassopus.so"];
#endif
            foreach (string plugin in plugins) Bass.PluginLoad(System.IO.Path.Combine(AppContext.BaseDirectory, plugin));
            pluginsLoaded = true;
        }
        Bass.CurrentDevice = device;
        Bass.PlaybackBufferLength = 70;
        int bus = BassMix.CreateMixerStream(SAMPLE_RATE, 2, BassFlags.Float | BassFlags.MixerNonStop);
        if (bus != 0)
        {
            Bass.ChannelSetAttribute(bus, ChannelAttribute.Buffer, 0);
            Bass.ChannelPlay(bus);
        }
        return bus;
    }

    private void FreeRoute(int bus)
    {
        if (bus == 0) return;
        foreach (var clip in CurrentlyPlaying)
            foreach (int handle in clip.Handles.ToArray())
                if (routes.TryGetValue(handle, out int target) && target == bus)
                {
                    Bass.StreamFree(handle);
                    routes.Remove(handle);
                    clip.Handles.Remove(handle);
                }
    }

    private void RebuildDiscord()
    {
        StopMic();
        FreeRoute(soundsSub);
        if (soundsSub != 0) Bass.StreamFree(soundsSub);
        if (discordBus != 0) Bass.StreamFree(discordBus);
        soundsSub = discordBus = 0;
        discordDevice = -2;
        var device = ResolveOutput(config!.DiscordOutputDevice);
        DiscordStatus = string.IsNullOrEmpty(config.DiscordOutputDevice) ? DiscordRouteStatus.NotConfigured : DiscordRouteStatus.DeviceMissing;
        if (!string.IsNullOrEmpty(config.DiscordOutputDevice) && device.HasValue)
        {
            discordDevice = device.Value;
            discordBus = CreateBus(discordDevice);
            if (discordBus != 0)
            {
                soundsSub = BassMix.CreateMixerStream(SAMPLE_RATE, 2, BassFlags.Decode | BassFlags.Float | BassFlags.MixerNonStop);
                if (soundsSub != 0 && BassMix.MixerAddChannel(discordBus, soundsSub, BassFlags.MixerChanBuffer))
                    DiscordStatus = DiscordRouteStatus.Active;
                else windowManager.Value.ShowErrorString($"Could not create Discord sound bus: {Bass.LastError}");
            }
            else windowManager.Value.ShowErrorString($"Could not open Discord output: {Bass.LastError}");
        }
        foreach (var clip in CurrentlyPlaying) AddRoute(clip, soundsSub);
        StartMic();
        ApplyGains();
        Notify(nameof(DiscordStatus));
    }

    private void RebuildMonitor()
    {
        FreeRoute(monitorBus);
        if (monitorBus != 0) Bass.StreamFree(monitorBus);
        monitorBus = 0;
        monitorDevice = -2;
        var device = ResolveOutput(config!.MonitorOutputDevice);
        if (config.MonitorEnabled && device.HasValue && (discordBus == 0 || device.Value != discordDevice))
        {
            monitorDevice = device.Value;
            monitorBus = CreateBus(monitorDevice);
            if (monitorBus == 0) windowManager.Value.ShowErrorString($"Could not open monitor output: {Bass.LastError}");
        }
        foreach (var clip in CurrentlyPlaying) AddRoute(clip, monitorBus);
        ApplyGains();
        Notify(nameof(MonitorActive));
    }

    private void ApplyGains()
    {
        if (config == null) return;
        if (discordBus != 0) Bass.ChannelSetAttribute(discordBus, ChannelAttribute.Volume, config.MasterMuted ? 0 : config.MasterVolume / 100d);
        if (soundsSub != 0) Bass.ChannelSetAttribute(soundsSub, ChannelAttribute.Volume, config.SoundsToDiscordMuted ? 0 : config.SoundsToDiscordVolume / 100d);
        if (micPush != 0) Bass.ChannelSetAttribute(micPush, ChannelAttribute.Volume, config.MicMuted ? 0 : config.MicVolume / 100d);
        if (monitorBus != 0) Bass.ChannelSetAttribute(monitorBus, ChannelAttribute.Volume, config.MonitorMuted ? 0 : config.MonitorVolume / 100d);
    }

    private void StartMic()
    {
        MicError = null;
        if (config!.MicEnabled && discordBus != 0)
        {
            int device = -1;
            if (!string.IsNullOrEmpty(config.MicInputDevice) && config.MicInputDevice != ISoundEngine.DEFAULT_DEVICE_NAME && !inputs.TryGetValue(config.MicInputDevice, out device))
                MicError = "Microphone device not found. Choose another input.";
            else
            {
                Bass.CurrentDevice = discordDevice;
                micPush = Bass.CreateStream(SAMPLE_RATE, 2, BassFlags.Decode | BassFlags.Float, StreamProcedureType.Push);
                if (micPush != 0 && BassMix.MixerAddChannel(discordBus, micPush, BassFlags.MixerChanBuffer))
                {
                    recordInitialized = Bass.RecordInit(device);
                    if (recordInitialized)
                        recording = Bass.RecordStart(SAMPLE_RATE, 2, BassFlags.Float, 10, recordProcedure, IntPtr.Zero);
                }
                if (recording == 0)
                {
                    StopMic();
                    MicError = "Microphone access was denied or the input could not be opened. Allow it in System Settings → Privacy & Security → Microphone, then check the input device.";
                }
            }
        }
        ApplyGains();
        Notify(nameof(MicError));
        Notify(nameof(MicActive));
    }

    private void StopMic()
    {
        // Unpublish first; a callback that already captured the handle can finish safely.
        int push = micPush;
        micPush = 0;
        if (recording != 0) Bass.ChannelStop(recording);
        recording = 0;
        if (recordInitialized) Bass.RecordFree();
        recordInitialized = false;
        if (push != 0) Bass.StreamFree(push);
        micPeak = 0;
    }

    private bool RecordData(int handle, IntPtr buffer, int length, IntPtr user)
    {
        int push = micPush;
        int mode = micChannelMode;
        if (push == 0 || disposed) return true;
        float peak = 0;
        int count = length / sizeof(float);
        for (int offset = 0; offset < count;)
        {
            int n = Math.Min(recordBuffer.Length, count - offset);
            Marshal.Copy(IntPtr.Add(buffer, offset * sizeof(float)), recordBuffer, 0, n);
            peak = Math.Max(peak, ProcessMicSamples(recordBuffer.AsSpan(0, n), mode));
            // Bound latency if the output is interrupted. A stale handle fails harmlessly.
            if (Bass.StreamPutData(push, IntPtr.Zero, 0) < SAMPLE_RATE * 2 * sizeof(float) / 4)
                Bass.StreamPutData(push, recordBuffer, n * sizeof(float));
            offset += n;
        }
        micPeak = peak;
        return true;
    }

    internal static float ProcessMicSamples(Span<float> samples, int mode)
    {
        float peak = 0;
        for (int i = 0; i + 1 < samples.Length; i += 2)
        {
            if (mode == 0) samples[i + 1] = samples[i];
            else if (mode == 1) samples[i] = samples[i + 1];
            peak = Math.Max(peak, Math.Max(Math.Abs(samples[i]), Math.Abs(samples[i + 1])));
        }
        return Math.Clamp(peak, 0, 1);
    }

    private void AddRoute(PlayingClip playing, int bus)
    {
        int device;
        lock (bass_lock)
        {
            if (bus == 0 || playing.FreeAt != 0 || disposed) return;
            device = bus == monitorBus ? monitorDevice : discordDevice;
        }
        // Device selection is per-thread. File opening/decoder initialization must not hold bass_lock.
        Bass.CurrentDevice = device;
        int handle = Bass.CreateStream(playing.Source.AudioFilePath, 0, 0, BassFlags.Decode | BassFlags.Float | (playing.LoopClip ? BassFlags.Loop : 0));
        if (handle == 0) { windowManager.Value.ShowErrorString($"Could not decode {playing.Name}: {Bass.LastError}"); return; }
        lock (bass_lock)
        {
            if (disposed || (bus != soundsSub && bus != monitorBus))
            {
                Bass.StreamFree(handle);
                return;
            }
            if (playing.CurrentPos > 0) Bass.ChannelSetPosition(handle, Bass.ChannelSeconds2Bytes(handle, playing.CurrentPos));
            Bass.ChannelSetAttribute(handle, ChannelAttribute.Volume, playing.ClipGain * playing.Volume / 100d);
            if (!BassMix.MixerAddChannel(bus, handle, BassFlags.MixerChanDownMix | BassFlags.MixerChanBuffer))
            {
                Bass.StreamFree(handle);
                windowManager.Value.ShowErrorString($"Could not route {playing.Name}: {Bass.LastError}");
                return;
            }
            playing.Handles.Add(handle);
            routes[handle] = bus;
        }
    }

    public void Play(SoundClip source, bool fromQueue = false) => OnUI(() =>
    {
        string id = source.Id ?? source.AudioFilePath;
        if (!fromQueue && configManager.Value.Config.StopAudioOnRepeatTrigger &&
            (CurrentlyPlaying.Any(c => c.SoundClipId == id) || Queued.Any(c => c.Id == id)))
        {
            foreach (var clip in CurrentlyPlaying.Where(c => c.SoundClipId == id).ToArray()) clip.StopPlayback();
            foreach (var clip in Queued.Where(c => c.Id == id).ToArray()) Queued.Remove(clip);
            return;
        }
        if (!BrowseIO.ValidAudioFile(source.AudioFilePath, true, source)) return;
        if (config == null) RefreshDevices();
        var playing = new PlayingClip(source.Name, id, "Discord / monitor", 0, 1, source.LoopClip, 80)
        {
            Source = source.ShallowCopy(),
            Color = PadColors.Resolve(source.Color, id),
            ClipGain = Math.Clamp(source.Volume, 0, 200) / 100d
        };
        AddRoute(playing, soundsSub);
        AddRoute(playing, monitorBus);
        lock (bass_lock)
        {
            if (playing.Handles.Count == 0) return;
            int handle = playing.Handles[0];
            playing.Length = Bass.ChannelBytes2Seconds(handle, Bass.ChannelGetLength(handle));
            if (playing.Length <= 0) { foreach (int h in playing.Handles) { Bass.StreamFree(h); routes.Remove(h); } return; }
            CurrentlyPlaying.Add(playing);
        }
    });

    private void Tick(object? sender, EventArgs e)
    {
        SoundClip? next = null;
        lock (bass_lock)
        {
            foreach (var clip in CurrentlyPlaying.ToArray())
            {
                if (clip.FreeAt != 0)
                {
                    if (Environment.TickCount64 >= clip.FreeAt) FreeClip(clip);
                    continue;
                }
                if (clip.Handles.Count == 0) { FreeClip(clip); continue; }
                int handle = clip.Handles[0];
                long position = BassMix.ChannelGetPosition(handle);
                if (position >= 0) clip.CurrentPos = Bass.ChannelBytes2Seconds(handle, position);
                if (!clip.LoopClip && (clip.CurrentPos >= clip.Length - .005 || Bass.ChannelIsActive(handle) == PlaybackState.Stopped))
                {
                    clip.CurrentPos = clip.Length;
                    FreeClip(clip);
                }
                else if (!clip.LoopClip && clip.FadeOutMilis > 0 && clip.RemainingMilis <= clip.FadeOutMilis)
                    StopPlaying(handle, clip.RemainingMilis, clip.FadeOutMilis);
            }
            if (CurrentlyPlaying.Count == 0 && Queued.Count > 0)
            {
                next = Queued[0];
                Queued.RemoveAt(0);
            }
        }
        if (next != null) Play(next, true);
    }

    private void FreeClip(PlayingClip clip)
    {
        foreach (int handle in clip.Handles) { Bass.StreamFree(handle); routes.Remove(handle); }
        clip.Handles.Clear();
        CurrentlyPlaying.Remove(clip);
    }
    public void SetPlayingVolume(PlayingClip clip)
    {
        lock (bass_lock)
            if (clip.FreeAt == 0)
                foreach (int h in clip.Handles) Bass.ChannelSetAttribute(h, ChannelAttribute.Volume, clip.ClipGain * clip.Volume / 100d);
    }
    public void StopPlaying(int handle, double remainingMilis, int fadeOutMilis = 0, bool stopped = false) => OnUI(() =>
    {
        lock (bass_lock)
        {
            var clip = CurrentlyPlaying.FirstOrDefault(c => c.Handles.Contains(handle));
            if (clip == null) return;
            int duration = (int)Math.Max(0, Math.Min(remainingMilis, fadeOutMilis));
            if (duration == 0 || stopped) FreeClip(clip);
            else if (clip.FreeAt == 0)
            {
                foreach (int h in clip.Handles) Bass.ChannelSlideAttribute(h, ChannelAttribute.Volume, 0, duration);
                clip.FreeAt = Environment.TickCount64 + duration;
            }
        }
    });
    public void AddToQueue(SoundClip source) => OnUI(() => Queued.Add(source.ShallowCopy()));
    public void RemoveFromQueue(SoundClip clip) => OnUI(() => Queued.Remove(clip));
    public void Reset() => OnUI(() =>
    {
        Queued.Clear();
        foreach (var clip in CurrentlyPlaying.ToArray()) clip.StopPlayback();
    });
    public void CheckDeviceExistsAndGenerateErrors(OutputProfile profile) { } // Legacy profiles no longer route playback.

    private static float Peak(int packed) => packed == -1 ? 0 : Math.Clamp(Math.Max(packed & 65535, (packed >> 16) & 65535) / 32768f, 0, 1);
    public MixerLevels GetLevels()
    {
        if (!Monitor.TryEnter(bass_lock)) return lastLevels;
        try
        {
            lastLevels = new(micPeak, soundsSub == 0 ? 0 : Peak(BassMix.ChannelGetLevel(soundsSub)),
                discordBus == 0 ? 0 : Peak(Bass.ChannelGetLevel(discordBus)), monitorBus == 0 ? 0 : Peak(Bass.ChannelGetLevel(monitorBus)));
            return lastLevels;
        }
        finally { Monitor.Exit(bass_lock); }
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= Tick;
        lock (bass_lock)
        {
            disposed = true;
            if (config != null)
            {
                config.PropertyChanged -= ConfigChanged;
                configManager.Value.PropertyChanged -= ConfigReplaced;
            }
            StopMic();
            foreach (var clip in CurrentlyPlaying.ToArray()) FreeClip(clip);
            Queued.Clear();
            if (soundsSub != 0) Bass.StreamFree(soundsSub);
            if (discordBus != 0) Bass.StreamFree(discordBus);
            if (monitorBus != 0) Bass.StreamFree(monitorBus);
            if (pluginsLoaded) Bass.PluginFree(0);
            foreach (int device in initializedDevices) { Bass.CurrentDevice = device; Bass.Free(); }
        }
    }
}
