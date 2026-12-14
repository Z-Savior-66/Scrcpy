using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using ScrcpyLauncher.Helpers;
using ScrcpyLauncher.Models;
using ScrcpyLauncher.Services;

namespace ScrcpyLauncher;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<DeviceInfo> _devices = new();
    private readonly DispatcherTimer _refreshTimer;
    private readonly DispatcherTimer _latencyTimer;
    private readonly AppSettings _settings;
    private readonly AdbService _adb;
    private ScrcpySession? _session;
    private LatencyProbe? _latencyProbe;
    private string? _scrcpyPath;
    private string? _adbPath;
    private bool _refreshing;
    private bool _measuringLatency;
    private bool _closingAfterStop;
    private bool _applyingPreset;

    public MainWindow()
    {
        InitializeComponent();

        _settings = SettingsStore.Load();
        _adb = new AdbService(() => _adbPath);
        DeviceList.ItemsSource = _devices;

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _refreshTimer.Tick += async (_, _) => await RefreshDevicesAsync();

        _latencyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _latencyTimer.Tick += async (_, _) => await UpdateLatencyAsync();

        ResolvePaths();
        PresetAutoButton.Tag = "active";
    }

    private void ResolvePaths()
    {
        _scrcpyPath = ScrcpyLocator.FindScrcpy(_settings.ScrcpyPath);
        var previousAdb = _adbPath;
        _adbPath = ScrcpyLocator.FindAdb(_settings.AdbPath, _scrcpyPath);
        if (previousAdb != _adbPath) DisposeLatencyProbe();

        SettingsButton.ToolTip = _scrcpyPath ?? "未找到 scrcpy，点击选择 scrcpy.exe";
        AdbStatusText.Text = _adbPath == null ? "adb  未找到" : $"adb  {_adbPath}";
        AdbDot.Fill = (Brush)FindResource(_adbPath == null ? "DangerDotBrush" : "MintBrush");
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        WindowHelper.ApplyLightTitleBar(this);
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _refreshTimer.Start();
        _latencyTimer.Start();
        try
        {
            await _adb.StartServerAsync();
        }
        catch
        {
            // 启动 adb server 失败时交由设备列表刷新报错
        }
        await RefreshDevicesAsync();
    }

    private async Task RefreshDevicesAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            if (_adbPath == null)
            {
                SyncDevices(Array.Empty<DeviceInfo>());
                return;
            }

            var devices = await _adb.ListDevicesAsync();
            SyncDevices(devices);
        }
        catch (Exception ex)
        {
            AdbStatusText.Text = $"adb 调用失败：{ex.Message}";
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void SyncDevices(IReadOnlyList<DeviceInfo> devices)
    {
        var selectedSerial = (DeviceList.SelectedItem as DeviceInfo)?.Serial;
        var incoming = devices.Select(d => d.Serial).ToHashSet();

        foreach (var stale in _devices.Where(d => !incoming.Contains(d.Serial)).ToList())
        {
            _devices.Remove(stale);
        }

        foreach (var device in devices)
        {
            var current = _devices.FirstOrDefault(d => d.Serial == device.Serial);
            if (current == null)
            {
                _devices.Add(device);
            }
            else
            {
                current.Model = device.Model;
                current.Product = device.Product;
                current.Codename = device.Codename;
                current.State = device.State;
            }
        }

        if (selectedSerial != null)
        {
            DeviceList.SelectedItem = _devices.FirstOrDefault(d => d.Serial == selectedSerial);
        }
        else if (_devices.Count > 0 && DeviceList.SelectedItem == null)
        {
            DeviceList.SelectedIndex = 0;
        }

        EmptyHint.Visibility = _devices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateLaunchState();
    }

    private void DeviceList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        DisposeLatencyProbe();
        LatencyText.Text = "延迟 --";
        UpdateLaunchState();
        _ = UpdateLatencyAsync();
    }

    private async Task UpdateLatencyAsync()
    {
        if (_measuringLatency) return;

        var selected = DeviceList.SelectedItem as DeviceInfo;
        if (selected is not { IsReady: true } || _adbPath == null)
        {
            DisposeLatencyProbe();
            LatencyText.Text = "延迟 --";
            return;
        }

        if (_latencyProbe == null || _latencyProbe.Serial != selected.Serial || _latencyProbe.AdbPath != _adbPath)
        {
            DisposeLatencyProbe();
            _latencyProbe = new LatencyProbe(_adbPath, selected.Serial);
            LatencyText.Text = "延迟 --";
        }

        _measuringLatency = true;
        try
        {
            var ms = await _latencyProbe.MeasureAsync();
            if (!ReferenceEquals(DeviceList.SelectedItem, selected)) return;
            LatencyText.Text = ms is { } value ? $"延迟 {value} ms" : "延迟 --";
        }
        catch
        {
            LatencyText.Text = "延迟 --";
        }
        finally
        {
            _measuringLatency = false;
        }
    }

    private void DisposeLatencyProbe()
    {
        _latencyProbe?.Dispose();
        _latencyProbe = null;
    }

    private void UpdateLaunchState()
    {
        var running = _session?.IsRunning == true;
        var selected = DeviceList.SelectedItem as DeviceInfo;

        LaunchButton.IsEnabled = !running && selected is { IsReady: true } && _scrcpyPath != null;
        StopButton.IsEnabled = running;
        LogDot.Fill = (Brush)FindResource(running ? "MintBrush" : "LogMutedBrush");

        UpdateDeviceHeader(selected);
    }

    private void UpdateDeviceHeader(DeviceInfo? selected)
    {
        if (selected == null)
        {
            DeviceNameText.Text = "未选择设备";
            DeviceNameText.Foreground = (Brush)FindResource("MutedInkBrush");
            DeviceSerialText.Visibility = Visibility.Collapsed;
            StatusPill.Visibility = Visibility.Collapsed;
            LatencyText.Visibility = Visibility.Collapsed;
            return;
        }

        DeviceNameText.Text = selected.DisplayName;
        DeviceNameText.Foreground = (Brush)FindResource("InkBrush");
        DeviceSerialText.Text = selected.Serial;
        DeviceSerialText.Visibility = Visibility.Visible;
        StatusPill.Visibility = Visibility.Visible;
        LatencyText.Visibility = Visibility.Visible;
        StatusPillText.Text = selected.StateLabel;

        var (background, foreground) = selected.State switch
        {
            "device" => ((Brush)FindResource("ReadyBgBrush"), (Brush)FindResource("ReadyFgBrush")),
            "unauthorized" => ((Brush)FindResource("WarnBgBrush"), (Brush)FindResource("WarnFgBrush")),
            "offline" => ((Brush)FindResource("DangerBgBrush"), (Brush)FindResource("DangerFgBrush")),
            _ => ((Brush)FindResource("NeutralBgBrush"), (Brush)FindResource("NeutralFgBrush")),
        };
        StatusPill.Background = background;
        StatusPillText.Foreground = foreground;
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshDevicesAsync();

    private void DeviceList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (LaunchButton.IsEnabled) Launch_Click(sender, e);
    }

    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (_session?.IsRunning == true) return;

        var device = DeviceList.SelectedItem as DeviceInfo;
        if (device is not { IsReady: true } || _scrcpyPath == null) return;

        if (!TryReadOptions(out var options, out var error))
        {
            MessageBox.Show(this, error, "参数错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var args = ScrcpyArgumentBuilder.Build(device.Serial, options);
        AppendLog($"> {Path.GetFileName(_scrcpyPath)} {string.Join(' ', args)}");

        var session = new ScrcpySession();
        session.LogReceived += line => Dispatcher.BeginInvoke(() => AppendLog(LogTranslator.Translate(line)));
        session.Exited += code => Dispatcher.BeginInvoke(() => OnSessionExited(session, code));

        try
        {
            session.Start(_scrcpyPath, _adbPath, device.Serial, args);
        }
        catch (Exception ex)
        {
            session.Dispose();
            MessageBox.Show(this, $"启动 scrcpy 失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        _session = session;
        SessionStatusText.Text = $"正在镜像 {device.DisplayName}";
        UpdateLaunchState();
    }

    private bool TryReadOptions(out LaunchOptions options, out string error)
    {
        options = new LaunchOptions
        {
            NoAudio = NoAudioCheck.IsChecked == true,
            StayAwake = StayAwakeCheck.IsChecked == true,
            Fullscreen = FullscreenCheck.IsChecked == true,
            AlwaysOnTop = AlwaysOnTopCheck.IsChecked == true,
        };
        error = "";

        if (!string.IsNullOrWhiteSpace(MaxSizeBox.Text))
        {
            if (!int.TryParse(MaxSizeBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxSize) || maxSize <= 0)
            {
                error = "最大尺寸必须是正整数。";
                return false;
            }
            options.MaxSize = maxSize;
        }

        if (!string.IsNullOrWhiteSpace(BitRateBox.Text))
        {
            options.VideoBitRate = BitRateBox.Text.Trim();
        }

        if (!string.IsNullOrWhiteSpace(MaxFpsBox.Text))
        {
            if (!int.TryParse(MaxFpsBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxFps) || maxFps <= 0)
            {
                error = "帧率必须是正整数。";
                return false;
            }
            options.MaxFps = maxFps;
        }

        return true;
    }

    private void OnSessionExited(ScrcpySession session, int code)
    {
        if (!ReferenceEquals(_session, session)) return;

        _session = null;
        var label = code switch
        {
            0 => "正常退出",
            1 => "连接失败",
            2 => "设备已断开",
            _ => "已退出",
        };
        AppendLog($"scrcpy 退出，代码 {code}（{label}）");
        SessionStatusText.Text = $"空闲 · 上次{label}";
        session.Dispose();
        UpdateLaunchState();
    }

    private async void Stop_Click(object sender, RoutedEventArgs e) => await StopSessionAsync();

    private async Task StopSessionAsync()
    {
        var session = _session;
        if (session is not { IsRunning: true }) return;

        StopButton.IsEnabled = false;
        SessionStatusText.Text = "正在停止…";
        await session.StopAsync();

        if (ReferenceEquals(_session, session) && !session.IsRunning)
        {
            OnSessionExited(session, session.CurrentExitCode ?? -1);
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择 scrcpy.exe",
            Filter = "scrcpy (scrcpy.exe)|scrcpy.exe|可执行文件 (*.exe)|*.exe",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) != true) return;

        _settings.ScrcpyPath = dialog.FileName;
        _settings.AdbPath = null;
        SettingsStore.Save(_settings);

        ResolvePaths();
        _ = RefreshDevicesAsync();
        UpdateLaunchState();
    }

    private void ClearLog_Click(object sender, RoutedEventArgs e) => LogBox.Clear();

    private void CollapseLog_Click(object sender, RoutedEventArgs e)
    {
        var collapse = LogBody.Visibility == Visibility.Visible;
        LogBody.Visibility = collapse ? Visibility.Collapsed : Visibility.Visible;
        LogRow.Height = collapse ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
        CollapseLogButton.Content = collapse ? "展开" : "折叠";
    }

    private void PresetAuto_Click(object sender, RoutedEventArgs e) => ApplyPreset(PresetAutoButton, "", "", "");

    private void PresetSmooth_Click(object sender, RoutedEventArgs e) => ApplyPreset(PresetSmoothButton, "1280", "4M", "30");

    private void PresetBalanced_Click(object sender, RoutedEventArgs e) => ApplyPreset(PresetBalancedButton, "1920", "8M", "60");

    private void PresetSharp_Click(object sender, RoutedEventArgs e) => ApplyPreset(PresetSharpButton, "2560", "16M", "60");

    private void ApplyPreset(Button button, string maxSize, string bitRate, string maxFps)
    {
        _applyingPreset = true;
        MaxSizeBox.Text = maxSize;
        BitRateBox.Text = bitRate;
        MaxFpsBox.Text = maxFps;
        _applyingPreset = false;
        SetActivePreset(button);
    }

    private void SetActivePreset(Button? active)
    {
        PresetAutoButton.Tag = null;
        PresetSmoothButton.Tag = null;
        PresetBalancedButton.Tag = null;
        PresetSharpButton.Tag = null;
        if (active != null) active.Tag = "active";
    }

    private void Option_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_applyingPreset || !IsLoaded) return;
        SetActivePreset(null);
    }

    private void Number_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void AppendLog(string line)
    {
        LogBox.AppendText(line + Environment.NewLine);
        if (LogBox.Text.Length > 200_000)
        {
            LogBox.Text = LogBox.Text[^150_000..];
        }
        LogBox.ScrollToEnd();
    }

    private async void Window_Closing(object? sender, CancelEventArgs e)
    {
        _refreshTimer.Stop();
        _latencyTimer.Stop();
        DisposeLatencyProbe();

        if (_session is { IsRunning: true } && !_closingAfterStop)
        {
            e.Cancel = true;
            _closingAfterStop = true;
            await StopSessionAsync();
            Close();
        }
    }
}
