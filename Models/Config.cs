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
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Amplitude.Models
{
    public class Config : INotifyPropertyChanged
    {
        private string _discordOutputDevice = "";
        public string DiscordOutputDevice
        {
            get => _discordOutputDevice;
            set { var next = value ?? ""; if (_discordOutputDevice != next) { _discordOutputDevice = next; OnPropertyChanged(); } }
        }

        private bool _monitorEnabled = true;
        public bool MonitorEnabled
        {
            get => _monitorEnabled;
            set { var next = value; if (_monitorEnabled != next) { _monitorEnabled = next; OnPropertyChanged(); } }
        }

        private string _monitorOutputDevice = Amplitude.Helpers.ISoundEngine.DEFAULT_DEVICE_NAME;
        public string MonitorOutputDevice
        {
            get => _monitorOutputDevice;
            set { var next = value ?? ""; if (_monitorOutputDevice != next) { _monitorOutputDevice = next; OnPropertyChanged(); } }
        }

        private bool _micEnabled = false;
        public bool MicEnabled
        {
            get => _micEnabled;
            set { var next = value; if (_micEnabled != next) { _micEnabled = next; OnPropertyChanged(); } }
        }

        private string _micInputDevice = "";
        public string MicInputDevice
        {
            get => _micInputDevice;
            set { var next = value ?? ""; if (_micInputDevice != next) { _micInputDevice = next; OnPropertyChanged(); } }
        }

        private int _micChannelMode = 0;
        public int MicChannelMode
        {
            get => _micChannelMode;
            set { var next = System.Math.Clamp(value, 0, 2); if (_micChannelMode != next) { _micChannelMode = next; OnPropertyChanged(); } }
        }

        private bool _micMuted = false;
        public bool MicMuted
        {
            get => _micMuted;
            set { var next = value; if (_micMuted != next) { _micMuted = next; OnPropertyChanged(); } }
        }

        private int _micVolume = 100;
        public int MicVolume
        {
            get => _micVolume;
            set { var next = System.Math.Clamp(value, 0, 200); if (_micVolume != next) { _micVolume = next; OnPropertyChanged(); } }
        }

        private int _soundsToDiscordVolume = 100;
        public int SoundsToDiscordVolume
        {
            get => _soundsToDiscordVolume;
            set { var next = System.Math.Clamp(value, 0, 150); if (_soundsToDiscordVolume != next) { _soundsToDiscordVolume = next; OnPropertyChanged(); } }
        }

        private bool _soundsToDiscordMuted = false;
        public bool SoundsToDiscordMuted
        {
            get => _soundsToDiscordMuted;
            set { var next = value; if (_soundsToDiscordMuted != next) { _soundsToDiscordMuted = next; OnPropertyChanged(); } }
        }

        private int _masterVolume = 100;
        public int MasterVolume
        {
            get => _masterVolume;
            set { var next = System.Math.Clamp(value, 0, 150); if (_masterVolume != next) { _masterVolume = next; OnPropertyChanged(); } }
        }

        private bool _masterMuted = false;
        public bool MasterMuted
        {
            get => _masterMuted;
            set { var next = value; if (_masterMuted != next) { _masterMuted = next; OnPropertyChanged(); } }
        }

        private int _monitorVolume = 70;
        public int MonitorVolume
        {
            get => _monitorVolume;
            set { var next = System.Math.Clamp(value, 0, 150); if (_monitorVolume != next) { _monitorVolume = next; OnPropertyChanged(); } }
        }

        private bool _monitorMuted = false;
        public bool MonitorMuted
        {
            get => _monitorMuted;
            set { var next = value; if (_monitorMuted != next) { _monitorMuted = next; OnPropertyChanged(); } }
        }

        private System.Collections.Generic.List<string> _boardOrder = [];
        public System.Collections.Generic.List<string> BoardOrder
        {
            get => _boardOrder;
            set { var next = value ?? []; if (_boardOrder != next) { _boardOrder = next; OnPropertyChanged(); } }
        }

        private int _padSize = 1;
        public int PadSize
        {
            get => _padSize;
            set { var next = System.Math.Clamp(value, 0, 2); if (_padSize != next) { _padSize = next; OnPropertyChanged(); } }
        }

        private bool _discordSetupAcknowledged = false;
        public bool DiscordSetupAcknowledged
        {
            get => _discordSetupAcknowledged;
            set { var next = value; if (_discordSetupAcknowledged != next) { _discordSetupAcknowledged = next; OnPropertyChanged(); } }
        }

        private string _language = ""; // Start blank, so that system language can be attempted first
        public string Language
        {
            get => _language;
            set
            {
                if (value != _language)
                {
                    _language = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _globalKillAudioHotkey = "";
        public string GlobalKillAudioHotkey
        {
            get => _globalKillAudioHotkey;
            set
            {
                if (value != _globalKillAudioHotkey)
                {
                    _globalKillAudioHotkey = value;
                }
                OnPropertyChanged(); // Alert even if not changed
            }
        }

        private bool _stopAudioOnRepeatTrigger = false;
        public bool StopAudioOnRepeatTrigger
        {
            get => _stopAudioOnRepeatTrigger;
            set
            {
                if (value != _stopAudioOnRepeatTrigger)
                {
                    _stopAudioOnRepeatTrigger = value;
                    OnPropertyChanged();
                }
            }
        }

        private bool _degradedX11InputMode = false;
        public bool DegradedX11InputMode
        {
            get => _degradedX11InputMode;
            set
            {
                if (value != _degradedX11InputMode)
                {
                    _degradedX11InputMode = value;
                    OnPropertyChanged();
                }
            }
        }

        public Config()
        {
            Language = Localizer.Instance.TryUseSystemLanguageFallbackEnglish();
        }

        public Config ShallowCopy()
        {
            var copy = (Config)MemberwiseClone();
            copy.PropertyChanged = null;
            copy._boardOrder = [.. _boardOrder];
            return copy;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
