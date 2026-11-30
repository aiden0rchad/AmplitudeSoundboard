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

using Amplitude.Localization;
using Amplitude.Models;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Amplitude.Helpers
{
    [JsonSerializable(typeof(Config))]
    public partial class ConfigManagerContext : JsonSerializerContext { }

    public class ConfigManager : INotifyPropertyChanged
    {
        private readonly HotkeysManager _hotkeysManager;
        private readonly JsonIoManager _jsonIoManager;
        private readonly Lazy<WindowManager> _windowManager;

        private HotkeysManager HotkeysManager => _hotkeysManager;
        private JsonIoManager JsonIoManager => _jsonIoManager;
        private WindowManager WindowManager => _windowManager.Value;

        private Config _config;
        private string registeredStopHotkey = "";
        public Config Config => _config;

        private const string CONFIG_FILE_LOCATION = "options.json";

        public ConfigManager(HotkeysManager hotkeysManager, JsonIoManager jsonIoManager, Lazy<WindowManager> windowManager)
        {
            _hotkeysManager = hotkeysManager;
            _jsonIoManager = jsonIoManager;
            _windowManager = windowManager;
            var retrievedConfig = RetrieveConfigFromFile();

            if (retrievedConfig != null)
            {
                _config = retrievedConfig;

                if (string.IsNullOrEmpty(_config.Language))
                {
                    _config.Language = Localizer.Instance.TryUseSystemLanguageFallbackEnglish();
                }
                else
                {
                    Localizer.Instance.ChangeLanguage(_config.Language);
                }

                RegisterConfigHotkeys(Config);
            }
            else
            {
                _config = new Config();
            }

            OnPropertyChanged(nameof(Config));
        }

        private void RegisterConfigHotkeys(Config value)
        {
            HotkeysManager.RegisterHotkeyAtStartup(HotkeysManager.MASTER_STOP_SOUND_HOTKEY, value.GlobalKillAudioHotkey);
            registeredStopHotkey = value.GlobalKillAudioHotkey;
        }

        public void SaveAndOverwriteConfig(Config config)
        {
            try
            {
                if (registeredStopHotkey != config.GlobalKillAudioHotkey)
                {
                    HotkeysManager.RemoveHotkey(HotkeysManager.MASTER_STOP_SOUND_HOTKEY, registeredStopHotkey);
                    HotkeysManager.RegisterHotkeyAtStartup(HotkeysManager.MASTER_STOP_SOUND_HOTKEY, config.GlobalKillAudioHotkey);
                    registeredStopHotkey = config.GlobalKillAudioHotkey;
                }
                if (_config.Language != config.Language)
                {
                    Localizer.Instance.ChangeLanguage(config.Language);
                }

                var json = JsonIoManager.ConvertObjectsToJSON(config);
                JsonIoManager.SaveJSONToFile(CONFIG_FILE_LOCATION, json);
                _config = config;
            }
            catch (Exception e)
            {
                WindowManager.ShowErrorString(e.Message);
            }
            OnPropertyChanged(nameof(Config));
        }

        public Config? RetrieveConfigFromFile()
        {
            try
            {
                string json = JsonIoManager.RetrieveJSONFromFile(CONFIG_FILE_LOCATION);
                if (!string.IsNullOrEmpty(json))
                {
                    return JsonIoManager.ConvertObjectsFromJSON<Config>(json);
                }
            }
            catch (Exception e)
            {
                WindowManager.ShowErrorString(e.Message);
            }
            return null;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
