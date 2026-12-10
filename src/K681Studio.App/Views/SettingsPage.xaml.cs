using System.Diagnostics;
using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace K681Studio.App.Views;

public sealed partial class SettingsPage : Page
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly DeviceService _device = DeviceService.Current;
    private bool _loading;

    public SettingsPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Loc.LanguageChanged += OnLanguageChanged;
        VersionText.Text = $"v{typeof(App).Assembly.GetName().Version?.ToString(3) ?? "1.4.0"}";
        ApplyLanguage();
        _loading = true;
        LanguageBox.SelectedIndex = _settings.Language == "ar" ? 1 : 0;
        ThemeBox.SelectedIndex = _settings.Theme switch { "Dark" => 1, "Light" => 2, _ => 0 };
        StartupToggle.IsOn = StartupService.IsEnabled;
        StartMinimizedToggle.IsOn = _settings.StartMinimized;
        TrayToggle.IsOn = _settings.CloseToTray;
        AutoConnectToggle.IsOn = _settings.AutoConnect;
        for (int i = 0; i < _device.Profile.SleepUiSeconds.Length; i++)
        {
            int seconds = _device.Profile.SleepUiSeconds[i];
            SleepBox.Items.Add(new ComboBoxItem { Content = $"{seconds / 60.0:0.#} min", Tag = i });
        }
        _loading = false;
        BackupPathText.Text = BackupStore.Root;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _device.Changed += (_, _) => DispatcherQueue.TryEnqueue(UpdateDeviceState);
        if (_device.Device is not null)
            await _device.RefreshAsync();
        UpdateDeviceState();
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(ApplyLanguage);

    private void UpdateDeviceState()
    {
        var page = _device.Page;
        bool canEdit = !_device.IsDemo && _device.Device is not null && page is not null;
        SleepBox.IsEnabled = canEdit;
        ModelText.Text = $"Model: {_device.Profile.DisplayName}";
        BatteryNote.Text = _device.State.BatteryPercent >= 0
            ? $"Battery: {_device.State.BatteryPercent}% (flags 0x{_device.State.BatteryFlags:X2})"
            : _device.IsDemo
                ? "Battery: demo mode."
                : _device.State.IsBluetooth && page is null
                    ? "Battery: not reported over Bluetooth. Press a key, reconnect, or use Fn+Alt on the keyboard."
                    : "Battery: not reported over the current link. Use Fn+Alt on the keyboard to see the level.";
        if (page is null) return;

        int idx = Array.IndexOf(_device.Profile.SleepHwValues, page.SleepHw);
        _loading = true;
        SleepBox.SelectedIndex = idx >= 0 ? idx : 0;
        _loading = false;
    }

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("settings.title");
        SubtitleText.Text = Loc.T("settings.subtitle");
        AppearanceTitle.Text = Loc.IsArabic ? "المظهر" : "Appearance";
        BehaviorTitle.Text = Loc.IsArabic ? "السلوك" : "Behavior";
        DeviceTitle.Text = Loc.T("common.device");
        BackupTitle.Text = Loc.IsArabic ? "النسخ الاحتياطي" : "Backups";
        AboutTitle.Text = Loc.IsArabic ? "حول استوديو K681" : "About K681 Studio";
        LanguageBox.Header = Loc.T("common.language");
        ThemeBox.Header = Loc.T("common.theme");
        StartupToggle.Header = Loc.T("common.startup");
        StartMinimizedToggle.Header = Loc.IsArabic ? "البدء مصغراً في شريط المهام" : "Start minimized to tray";
        TrayToggle.Header = Loc.IsArabic ? "زر الإغلاق يصغر إلى شريط المهام" : "Close button minimizes to tray";
        AutoConnectToggle.Header = Loc.IsArabic ? "الاتصال التلقائي" : "Auto-connect";
        SleepBox.Header = Loc.T("common.sleep");
        FlowDirection = Loc.FlowDirection;
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || LanguageBox.SelectedItem is not ComboBoxItem item) return;
        _settings.Language = item.Tag?.ToString() ?? "en";
        _settings.Save();
        Loc.Language = _settings.Language;
    }

    private void ThemeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || ThemeBox.SelectedItem is not ComboBoxItem item) return;
        _settings.Theme = item.Tag?.ToString() ?? "Default";
        _settings.Save();
        if (App.MainWindow?.Content is FrameworkElement root)
            root.RequestedTheme = _settings.Theme switch
            {
                "Dark" => ElementTheme.Dark,
                "Light" => ElementTheme.Light,
                _ => ElementTheme.Default,
            };
    }

    private void StartupToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.StartWithWindows = StartupToggle.IsOn;
        _settings.Save();
        StartupService.SetEnabled(StartupToggle.IsOn);
    }

    private void StartMinimizedToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.StartMinimized = StartMinimizedToggle.IsOn;
        _settings.Save();
    }

    private void TrayToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CloseToTray = TrayToggle.IsOn;
        _settings.Save();
    }

    private void AutoConnectToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.AutoConnect = AutoConnectToggle.IsOn;
        _settings.Save();
    }

    private async void SleepBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || SleepBox.SelectedItem is not ComboBoxItem item) return;
        if (!int.TryParse(item.Tag?.ToString(), out int idx)) return;
        try
        {
            await _device.SetSleepAsync(idx);
            ShowStatus("Sleep timer updated.");
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, error: true);
        }
    }

    private async void BackupNowButton_Click(object sender, RoutedEventArgs e)
    {
        var dir = await _device.BackupAsync();
        ShowStatus(dir is null ? "Backup is unavailable in demo mode." : $"Snapshot saved to {dir}");
    }

    private void OpenBackupsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(BackupStore.Root);
            Process.Start(new ProcessStartInfo { FileName = BackupStore.Root, UseShellExecute = true });
        }
        catch { }
    }

    private void ShowStatus(string message, bool error = false)
    {
        StatusBar.Severity = error ? InfoBarSeverity.Error : InfoBarSeverity.Success;
        StatusBar.Message = message;
        StatusBar.IsOpen = true;
    }
}
