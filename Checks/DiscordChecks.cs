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
using System.Collections.Generic;
using System.Text.Json;
using Amplitude.Controls;
using Amplitude.Helpers;
using Amplitude.Models;
namespace Amplitude.Checks;

internal static class DiscordChecks
{
    public static void Run()
    {
        static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("Check failed: " + name);
        }
        var config = JsonSerializer.Deserialize("{}", ConfigManagerContext.Default.Config)!;
        var jsonIo = new JsonIoManager(new Lazy<WindowManager>(() => throw new InvalidOperationException("Unexpected JSON error")));
        var legacyConfig = jsonIo.ConvertObjectsFromJSON<Config>("""
            {"GridSoundClipIds":[["one",null],[null,"two"]],"GridRows":2,"GridColumns":2,
             "AutoScaleTilesToWindow":true,"GridTileWidth":120,"GridTileHeight":90,
             "MasterVolume":83,"MonitorEnabled":false,"PadSize":2,"BoardOrder":["one"],"Language":"en"}
            """);
        Check(legacyConfig != null && legacyConfig.MasterVolume == 83 && !legacyConfig.MonitorEnabled &&
            legacyConfig.PadSize == 2 && legacyConfig.BoardOrder.Count == 1 && legacyConfig.BoardOrder[0] == "one" &&
            legacyConfig.Language == "en", "legacy-json options");
        var legacyClips = jsonIo.ConvertObjectsFromJSON<Dictionary<string, SoundClip>>("""
            {"one":{"Name":"Legacy clip","AudioFilePath":"legacy.wav","ImageFilePath":"legacy.png",
             "OutputProfileId":"old-profile","OutputSettings":[{"DeviceName":"Default","Volume":50}],
             "Volume":73,"LoopClip":true,"Hotkey":"LCtrl|K","Color":"#FFD166"}}
            """);
        Check(legacyClips != null && legacyClips.TryGetValue("one", out var legacyClip) &&
            legacyClip.Name == "Legacy clip" && legacyClip.AudioFilePath == "legacy.wav" &&
            legacyClip.ImageFilePath == "legacy.png" && legacyClip.Volume == 73 && legacyClip.LoopClip &&
            legacyClip.Hotkey == "LCtrl|K" && legacyClip.Color == "#FFD166", "legacy-json soundclips");
        Check(config.MonitorEnabled && !config.MicEnabled && config.MonitorVolume == 70 &&
            config.MasterVolume == 100 && config.MicChannelMode == 0 && config.BoardOrder.Count == 0, "old config defaults");
        config.MicVolume = 999; config.MasterVolume = -10; config.PadSize = 9;
        Check(config.MicVolume == 200 && config.MasterVolume == 0 && config.PadSize == 2, "config bounds");
        config.BoardOrder.Add("one");
        var copy = config.ShallowCopy();
        copy.BoardOrder.Add("two");
        Check(config.BoardOrder.Count == 1, "config order copy isolation");
        var restored = JsonSerializer.Deserialize(JsonSerializer.Serialize(config, ConfigManagerContext.Default.Config), ConfigManagerContext.Default.Config)!;
        Check(restored.BoardOrder.Count == 1 && restored.BoardOrder[0] == "one" && restored.MicVolume == 200, "config round trip");
        var clip = new SoundClip { Name = "Test", Color = "#FFD166", Hotkey = "LCtrl|K" };
        clip.InitializeId("one");
        int changed = 0;
        clip.PropertyChanged += (_, _) => changed++;
        var edit = clip.ShallowCopy();
        edit.Name = "Edited"; edit.Color = "#FF6B6B";
        Check(changed == 0 && clip.Name == "Test" && clip.Color == "#FFD166" && edit.Id == clip.Id, "edit copy isolation");
        var clips = new Dictionary<string, SoundClip> { ["one"] = clip };
        var clipType = SoundClipManagerContext.Default.DictionaryStringSoundClip;
        var roundTrip = JsonSerializer.Deserialize(JsonSerializer.Serialize(clips, clipType), clipType)!;
        Check(roundTrip["one"].Color == "#FFD166" && roundTrip["one"].Hotkey == "LCtrl|K", "clip color serialization");
        Check(HotkeyDisplay.Format("LCtrl|RShift|LAlt|Meta|Num1") == "Ctrl+Shift+Opt+Cmd+Num1" &&
            HotkeyDisplay.Format(null) == "" && HotkeyDisplay.Format("F5|Space") == "F5+Space", "hotkey labels");
        Check(PadColors.Resolve("", "one") == "#8B93A7" && PadColors.Resolve("#FFD166", "one") == "#FFD166" &&
            PadColors.Resolve("invalid", "one") == PadColors.Resolve("", "one"), "stable palette and color validation");
        Check(LevelMeter.Display(0) == 0 && LevelMeter.Display(1) == 1 && LevelMeter.Display(2) == 1 &&
            Math.Abs(LevelMeter.Display(Math.Pow(10, -30d / 20)) - .5) < .000001, "meter dB scale");
        float[] left = [.25f, -.5f, .8f, .1f];
        float[] right = [.. left], stereo = [.. left];
        Check(MSoundEngine.ProcessMicSamples(left, 0) == .8f && left[0] == left[1] && left[2] == left[3], "left mic centered");
        Check(MSoundEngine.ProcessMicSamples(right, 1) == .5f && right[0] == -.5f && right[1] == -.5f && right[2] == .1f && right[3] == .1f, "right mic centered");
        Check(MSoundEngine.ProcessMicSamples(stereo, 2) == .8f && stereo[0] == .25f && stereo[1] == -.5f, "stereo mic preserved");
        Console.WriteLine("Discord checks passed: config, serialization, legacy-json, copies, palette, hotkeys, meter, mic channels.");
    }
}
