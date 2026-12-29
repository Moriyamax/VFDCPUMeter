using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using VfdCpuMeter.Models;
using VfdCpuMeter.Services;

namespace VfdCpuMeter;

public partial class App : Application
{
    private const string MutexName = @"Local\VfdCpuMeter.SingleInstance";
    private const string ShowEventName = @"Local\VfdCpuMeter.ShowSettings";

    private Mutex? _mutex;
    private bool _ownsMutex;
    private EventWaitHandle? _showEvent;
    private CancellationTokenSource? _listenerCts;

    private SettingsStore? _store;
    private AppSettings? _settings;
    private SystemMonitor? _monitor;
    private MainWindow? _mainWindow;
    private SettingsWindow? _settingsWindow;
    private TrayIconService? _tray;
    private DispatcherTimer? _sampleTimer;
    private DispatcherTimer? _saveTimer;
    private bool _exiting;
    private int _errorCount;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // Single instance: a second launch simply brings up the settings window.
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        _ownsMutex = createdNew;
        if (!createdNew)
        {
            try
            {
                using var existing = EventWaitHandle.OpenExisting(ShowEventName);
                existing.Set();
            }
            catch (Exception)
            {
                // The first instance may still be starting; there is nothing else to do.
            }

            Shutdown();
            return;
        }

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        StartShowListener();

        _store = new SettingsStore();
        var firstRun = !File.Exists(_store.FilePath);
        _settings = _store.Load();

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer?.Stop();
            SaveNow();
        };

        _mainWindow = new MainWindow(_settings);
        _mainWindow.SettingsRequested += OpenSettings;
        _mainWindow.GeometryCommitted += OnGeometryCommitted;
        ApplySavedBounds();

        // Prime the CPU counter so the first visible value is a real measurement.
        _monitor = new SystemMonitor();
        _monitor.Sample();
        await Task.Delay(170);
        if (_exiting || _mainWindow is null || _monitor is null)
        {
            return;
        }

        _mainWindow.SetSample(_monitor.Sample());
        _mainWindow.Show();

        _tray = new TrayIconService();
        _tray.LeftClicked += OnTrayLeftClicked;
        _tray.RightClicked += OpenSettings;

        _sampleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.0) };
        _sampleTimer.Tick += (_, _) =>
        {
            if (_mainWindow is not null && _monitor is not null)
            {
                _mainWindow.SetSample(_monitor.Sample());
            }
        };
        _sampleTimer.Start();

        if (firstRun)
        {
            _ = ShowFirstRunHintAsync();
        }
    }

    private async Task ShowFirstRunHintAsync()
    {
        await Task.Delay(650);
        if (!_exiting)
        {
            _tray?.ShowBalloon("VFD CPU Meter", "左クリック: 固定/解除　右クリック: 設定");
        }
    }

    private void StartShowListener()
    {
        _listenerCts = new CancellationTokenSource();
        var token = _listenerCts.Token;
        var handle = _showEvent;
        if (handle is null)
        {
            return;
        }

        Task.Run(() =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (handle.WaitOne(200) && !token.IsCancellationRequested)
                    {
                        Dispatcher.BeginInvoke(new Action(OpenSettings));
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (InvalidOperationException)
                {
                    break;
                }
            }
        }, token);
    }

    private void ApplySavedBounds()
    {
        if (_mainWindow is null || _settings is null)
        {
            return;
        }

        Rect bounds;
        if (_settings.WindowLeft is { } left && _settings.WindowTop is { } top)
        {
            bounds = new Rect(left, top, _settings.WindowWidth, _settings.WindowHeight);
        }
        else
        {
            bounds = VfdCpuMeter.MainWindow.GetDefaultBounds();
        }

        _mainWindow.SetBounds(_mainWindow.ClampToVirtualScreen(bounds));
    }

    private void OnTrayLeftClicked()
    {
        _mainWindow?.ToggleUnlocked();
    }

    private void OpenSettings()
    {
        if (_exiting || _settings is null || _mainWindow is null)
        {
            return;
        }

        if (_settingsWindow is { IsLoaded: true })
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }

            _settingsWindow.Activate();
            return;
        }

        var window = new SettingsWindow(_settings, OnSettingsChanged, OnResetRequested, ExitApplication);
        _settingsWindow = window;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_settingsWindow, window))
            {
                _settingsWindow = null;
            }
        };
        window.Show();
        window.Activate();
    }

    private void OnSettingsChanged()
    {
        _mainWindow?.RefreshAppearance();
        ScheduleSave();
    }

    private void OnResetRequested()
    {
        if (_mainWindow is null)
        {
            return;
        }

        _mainWindow.ResetToDefaultBounds();
        _mainWindow.RefreshAppearance();
        CaptureGeometry();
        SaveNow();
    }

    private void OnGeometryCommitted(Rect bounds)
    {
        if (_settings is null)
        {
            return;
        }

        _settings.WindowLeft = bounds.Left;
        _settings.WindowTop = bounds.Top;
        _settings.WindowWidth = bounds.Width;
        _settings.WindowHeight = bounds.Height;
        SaveNow();
    }

    private void ScheduleSave()
    {
        if (_saveTimer is null)
        {
            return;
        }

        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void CaptureGeometry()
    {
        if (_settings is null || _mainWindow is null)
        {
            return;
        }

        var bounds = _mainWindow.GetBounds();
        _settings.WindowLeft = Math.Round(bounds.Left);
        _settings.WindowTop = Math.Round(bounds.Top);
        _settings.WindowWidth = Math.Round(bounds.Width);
        _settings.WindowHeight = Math.Round(bounds.Height);
    }

    private void SaveNow()
    {
        if (_settings is null || _store is null)
        {
            return;
        }

        CaptureGeometry();
        _store.Save(_settings);
    }

    public void ExitApplication()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _sampleTimer?.Stop();
        _saveTimer?.Stop();

        try
        {
            SaveNow();
        }
        catch (Exception)
        {
            // Never block shutdown on a failed save.
        }

        try
        {
            if (_settingsWindow is { } settingsWindow)
            {
                _settingsWindow = null;
                settingsWindow.Close();
            }
        }
        catch (Exception)
        {
            // Ignore errors while closing secondary windows.
        }

        try
        {
            _tray?.Dispose();
            _tray = null;
        }
        catch (Exception)
        {
            // Ignore tray cleanup errors.
        }

        try
        {
            _mainWindow?.CloseForExit();
        }
        catch (Exception)
        {
            // Ignore errors while closing the meter window.
        }

        Shutdown();
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        try
        {
            _saveTimer?.Stop();
            SaveNow();
        }
        catch (Exception)
        {
            // The OS is ending the session; do not block it.
        }

        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _exiting = true;
        try
        {
            _listenerCts?.Cancel();
        }
        catch (Exception)
        {
            // Ignore cancellation failures.
        }

        try
        {
            _tray?.Dispose();
            _tray = null;
        }
        catch (Exception)
        {
            // Ignore tray cleanup errors.
        }

        _showEvent?.Dispose();
        _showEvent = null;
        _listenerCts?.Dispose();
        _listenerCts = null;

        if (_ownsMutex)
        {
            try
            {
                _mutex?.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Not the owning thread; the OS still releases it when the process exits.
            }
        }

        _mutex?.Dispose();
        _mutex = null;
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VfdCpuMeter");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}{Environment.NewLine}{Environment.NewLine}",
                Encoding.UTF8);
        }
        catch (Exception)
        {
            // Logging must never mask the original error.
        }

        _errorCount++;
        if (_errorCount <= 3)
        {
            MessageBox.Show(
                "予期しないエラーが発生しました。\n設定画面を開き直すか、アプリを再起動してください。\n\n" + e.Exception.Message,
                "VFD CPU Meter",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        e.Handled = true;
    }
}
