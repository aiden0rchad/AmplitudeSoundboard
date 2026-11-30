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
using AmplitudeSoundboard;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Amplitude.Helpers
{
    [JsonSerializable(typeof(Theme))]
    public partial class ThemeManagerContext : JsonSerializerContext { }

    public class ThemeManager : INotifyPropertyChanged
    {
        private readonly JsonIoManager _jsonIoManager;
        private readonly Lazy<WindowManager> _windowManager;

        private JsonIoManager JsonIoManager => _jsonIoManager;
        private WindowManager WindowManager => _windowManager.Value;

        private const string THEME_FILE_LOCATION = "theme.json";

        private Theme _theme = new();
        public Theme Theme => _theme;

        public ThemeManager(JsonIoManager jsonIoManager, Lazy<WindowManager> windowManager)
        {
            _jsonIoManager = jsonIoManager;
            _windowManager = windowManager;
            var theme = RetrieveThemeFromFile();
            if (theme != null)
            {
                _theme = theme;
            }

            RefreshTheme();
        }

        // Light Defaults
        public static readonly Color DefaultLightAccentColor = Color.Parse("#F08A5D");
        public static readonly Color DefaultLightSecondaryColor = Color.Parse("#252A36");
        public static readonly Color DefaultLightTextBoxNormalColor = Color.Parse("#66ffffff");
        public static readonly Color DefaultLightTextBoxHighlightedColor = DefaultLightSecondaryColor;
        public static readonly Color DefaultLightSliderForegroundColor = DefaultLightSecondaryColor;
        public static readonly Color DefaultLightSliderBackgroundColor = DefaultLightAccentColor;
        public static readonly Color DefaultLightFadedTextBackgroundColor = Color.Parse("#BFBFC1");
        public static readonly Color DefaultLightBorderColor = DefaultLightAccentColor;
        public static readonly Color DefaultLightWindowBackgroundColor = Color.Parse("White");
        public static double DefaultLightWindowBackgroundOpacity => FeatureManager.IsFeatureEnabled(FeatureManager.Feature.BACKGROUND_OPACTIY) ? 0.5d : 1;

        public static readonly ExperimentalAcrylicMaterial DefaultLightAcrylic = new()
        {
            BackgroundSource = AcrylicBackgroundSource.Digger,
            TintColor = DefaultLightWindowBackgroundColor,
            TintOpacity = 1,
            MaterialOpacity = DefaultLightWindowBackgroundOpacity
        };

        // Dark Defaults
        public static readonly Color DefaultDarkAccentColor = Color.Parse("#F08A5D");
        public static readonly Color DefaultDarkSecondaryColor = Color.Parse("#EBAEFF");
        public static readonly Color DefaultDarkTextBoxNormalColor = Color.Parse("#66000000");
        public static readonly Color DefaultDarkTextBoxHighlightedColor = DefaultDarkSecondaryColor;
        public static readonly Color DefaultDarkSliderForegroundColor = DefaultDarkSecondaryColor;
        public static readonly Color DefaultDarkSliderBackgroundColor = DefaultDarkAccentColor;
        public static readonly Color DefaultDarkFadedTextBackgroundColor = Color.Parse("#171A21");
        public static readonly Color DefaultDarkBorderColor = DefaultDarkAccentColor;
        public static readonly Color DefaultDarkWindowBackgroundColor = Color.Parse("#0b1932");
        public static double DefaultDarkWindowBackgroundOpacity => FeatureManager.IsFeatureEnabled(FeatureManager.Feature.BACKGROUND_OPACTIY) ? 0.7d : 1;
        public static readonly ExperimentalAcrylicMaterial DefaultDarkAcrylic = new()
        {
            BackgroundSource = AcrylicBackgroundSource.Digger,
            TintColor = DefaultDarkWindowBackgroundColor,
            TintOpacity = 1,
            MaterialOpacity = DefaultDarkWindowBackgroundOpacity
        };

        public FontFamily TitleFont => FontFamily.Parse("avares://amplitude_soundboard/Assets/Fonts/JosefinSans/#Josefin Sans");
        public FontFamily BodyFont => FontFamily.Parse("avares://amplitude_soundboard/Assets/Fonts/OpenSans/#Open Sans");

        public Bitmap LaunchItem => GetBitmap(folder + "/LaunchItem.png");

        private string folder
        {
            get
            {
                string prefix = "avares://amplitude_soundboard/Assets/img";
                string fold;
                switch (Theme.SelectedThemeBase)
                {
                    case ThemeBase.LIGHT:
                        fold = "Light";
                        break;
                    default:
                        fold = "Dark";
                        break;
                }

                return prefix + "/" + fold;
            }
        }

        private Bitmap GetBitmap(string uriPath)
        {
            return new Bitmap(AssetLoader.Open(new Uri(uriPath)));
        }

        public void RefreshTheme()
        {
            if (App.Current == null)
            {
                return;
            }

            App.Current.RequestedThemeVariant = Theme.SelectedThemeBase switch
            {
                ThemeBase.LIGHT => ThemeVariant.Light,
                ThemeBase.DARK => ThemeVariant.Dark,
                _ => ThemeVariant.Dark,
            };

            Theme.RefreshAcrylic();
            OnPropertyChanged(nameof(Theme));
            OnPropertyChanged(nameof(LaunchItem));
        }



        private Theme? RetrieveThemeFromFile()
        {
            try
            {
                string json = JsonIoManager.RetrieveJSONFromFile(THEME_FILE_LOCATION);
                if (!string.IsNullOrEmpty(json))
                {
                    return JsonIoManager.ConvertObjectsFromJSON<Theme>(json);
                }
            }
            catch (Exception e)
            {
                WindowManager.ShowErrorString(e.Message);
            }
            return null;
        }


        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
