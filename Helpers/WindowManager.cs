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
using Amplitude.ViewModels;
using Amplitude.Views;
using AmplitudeSoundboard;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Timers;

namespace Amplitude.Helpers
{
    [JsonSerializable(typeof(Dictionary<string, WindowSizeAndPosition>))]
    public partial class WindowManagerContext : JsonSerializerContext { }

    public class WindowManager : INotifyPropertyChanged
    {
        private readonly Lazy<JsonIoManager> _jsonIoManager;
        private readonly Lazy<SoundClipManager> _soundClipManager;

        private JsonIoManager JsonIoManager => _jsonIoManager.Value;
        private SoundClipManager SoundClipManager => _soundClipManager.Value;

        public WindowManager(Lazy<JsonIoManager> jsonIoManager, Lazy<SoundClipManager> soundClipManager)
        {
            _jsonIoManager = jsonIoManager;
            _soundClipManager = soundClipManager;
            windowPositionAndScaleTimer.Elapsed += WindowPositionAndScaleTimerElapsed;
        }

        private readonly object windowPositionSaveLock = new object();

        private const int WINDOW_POSITION_AND_SCALE_TIMER_MS = 500;
        private Timer windowPositionAndScaleTimer = new Timer
        {
            Interval = WINDOW_POSITION_AND_SCALE_TIMER_MS,
            AutoReset = false,
        };

        private const string WINDOW_POSITION_FILE_LOCATION = "window-positions.json";

        private Dictionary<string, WindowSizeAndPosition> windowSizesAndPositions = new();

        public void EditClip(string id)
        {
            var clip = SoundClipManager.GetClip(id);
            if (clip == null || MainWindow?.DataContext is not MainWindowViewModel viewModel) return;
            viewModel.EditSound(clip);
            MainWindow.Show();
            if (MainWindow.WindowState == WindowState.Minimized) MainWindow.WindowState = WindowState.Normal;
            MainWindow.Activate();
        }

        private MainWindow? _mainWindow = null;
        public MainWindow? MainWindow => _mainWindow;

        public void SetMainWindow(MainWindow window)
        {
            if (windowSizesAndPositions.TryGetValue(MainWindow.WindowId, out var mainWindowData))
            {
                if (mainWindowData != null)
                {
                    if (mainWindowData.Height.HasValue)
                    {
                        window.Height = Math.Max(window.MinHeight, mainWindowData.Height.Value);
                    }
                    if (mainWindowData.Width.HasValue)
                    {
                        window.Width = Math.Max(window.MinWidth, mainWindowData.Width.Value);
                    }
                    if (mainWindowData.WindowPosition != null)
                    {
                        window.Position = mainWindowData.WindowPosition.ToPixelPoint();
                    }
                }
            }

            _mainWindow = window;
        }

        private WaylandHotkeysPrompt? _waylandHotkeysPromptWindow = null;

        public void ShowLinuxWaylandHotkeysPrompt()
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.InvokeAsync(ShowLinuxWaylandHotkeysPrompt);
                return;
            }

            if (_waylandHotkeysPromptWindow != null)
            {
                if (_waylandHotkeysPromptWindow.WindowState == WindowState.Minimized)
                {
                    _waylandHotkeysPromptWindow.WindowState = WindowState.Normal;
                }
                _waylandHotkeysPromptWindow.Activate();
                return;
            }

            _waylandHotkeysPromptWindow = new WaylandHotkeysPrompt();
            _waylandHotkeysPromptWindow.Closed += (_, _) => _waylandHotkeysPromptWindow = null;

            PixelPoint? pos = MainWindow?.Position;
            if (pos != null)
            {
                _waylandHotkeysPromptWindow.Position = new PixelPoint(pos.Value.X + 50, pos.Value.Y + 50);
            }

            _waylandHotkeysPromptWindow.Show();
            _waylandHotkeysPromptWindow.Activate();
        }

        public bool ErrorListWindowOpen = false;
        private ErrorList? _errorListWindow = null;
        public ErrorList ErrorListWindow
        {
            get
            {
                _errorListWindow ??= new ErrorList
                {
                    DataContext = new ErrorListViewModel(),
                };

                return _errorListWindow;
            }
        }

        public void ShowErrorString(string errorString)
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ShowErrorString(errorString);
                });
                return;
            }

            ((ErrorListViewModel?)ErrorListWindow.DataContext)?.AddErrorString(errorString);
            ShowErrorListWindow();
        }

        public void ShowErrorSoundClip(SoundClip clip, ErrorListViewModel.SoundClipErrorType errorType, string? additionalData = null)
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ShowErrorSoundClip(clip, errorType, additionalData);
                });
                return;
            }
            ((ErrorListViewModel?)ErrorListWindow.DataContext)?.AddErrorSoundClip(clip, errorType, additionalData);
            ShowErrorListWindow();
        }

        private void ShowErrorListWindow(PixelPoint? desiredPosition = null)
        {
            if (ErrorListWindowOpen)
            {
                if (ErrorListWindow.WindowState == WindowState.Minimized)
                {
                    ErrorListWindow.WindowState = WindowState.Normal;
                }
                ErrorListWindow.Activate();
            }
            else
            {
                ErrorListWindowOpen = true;
                if (desiredPosition != null)
                {
                    ErrorListWindow.Position = (PixelPoint)desiredPosition;
                }
                ErrorListWindow.Show();
                ErrorListWindow.Activate();
            }
        }

        public void WindowSizesOrPositionsChanged()
        {
            if (!windowPositionAndScaleTimer.Enabled)
            {
                windowPositionAndScaleTimer.Enabled = true;
            }
            else
            {
                windowPositionAndScaleTimer.Interval = WINDOW_POSITION_AND_SCALE_TIMER_MS;
            }
        }

        public async void SaveWindowSizesAndPositions()
        {
            var dict = CaptureWindowSizesAndPositions();
            await Task.Run(() =>
            {
                lock (windowPositionSaveLock)
                {
                    windowSizesAndPositions[MainWindow.WindowId] = dict[MainWindow.WindowId];

                    try
                    {
                        var json = JsonIoManager.ConvertObjectsToJSON(windowSizesAndPositions);
                        JsonIoManager.SaveJSONToFile(WINDOW_POSITION_FILE_LOCATION, json);
                    }
                    catch { }
                }
            });
        }

        private Dictionary<string, WindowSizeAndPosition> CaptureWindowSizesAndPositions()
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                return Dispatcher.UIThread.InvokeAsync(CaptureWindowSizesAndPositions).Result;
            }

            return new Dictionary<string, WindowSizeAndPosition>()
            {
                { MainWindow.WindowId, new WindowSizeAndPosition(MainWindow?.Position, MainWindow?.Height, MainWindow?.Width) },
            };
        }

        public void ReadWindowSizesAndPositions()
        {
            lock (windowPositionSaveLock)
            {
                try
                {
                    var saved = JsonIoManager.RetrieveJSONFromFile(WINDOW_POSITION_FILE_LOCATION);
                    var processed = JsonIoManager.ConvertObjectsFromJSON<Dictionary<string, WindowSizeAndPosition>>(saved);

                    if (processed != null)
                    {
                        windowSizesAndPositions = processed;
                    }
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e);
                }
            }
        }
        public void ClearWindowSizesAndPositions()
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.InvokeAsync(ClearWindowSizesAndPositions);
                return;
            }

            lock (windowPositionSaveLock)
            {
                windowSizesAndPositions = new();
                try
                {
                    File.Delete(WINDOW_POSITION_FILE_LOCATION);
                }
                catch { }
            }
        }

        private void WindowPositionAndScaleTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    WindowPositionAndScaleTimerElapsed(sender, e);
                });
                return;
            }

            SaveWindowSizesAndPositions();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
