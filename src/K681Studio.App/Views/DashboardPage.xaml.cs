using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Navigation;

namespace K681Studio.App.Views;

public sealed partial class DashboardPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private DispatcherQueueTimer? _brightnessTimer;
    private int _pendingBrightness;
    private bool _suppressBrightness;

    public DashboardPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Loc.LanguageChanged += OnLanguageChanged;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _device.Changed += OnDeviceChanged;
        ApplyLanguage();
        UpdateUi();
        try { await _device.RefreshAsync(loadRgb: false); } catch { }
        var page = _device.Page;
        if (page is not null && (page.CustomFlag || page.Effect == 19) && _device.Rgb is null)
        {
            try { await _device.RefreshAsync(loadRgb: true); } catch { }
        }
        UpdateUi();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _device.Changed -= OnDeviceChanged;
        Loc.LanguageChanged -= OnLanguageChanged;
        _brightnessTimer?.Stop();
    }

    private void OnDeviceChanged(object? sender, EventArgs e)
    {
        DispatcherQueue.TryEnqueue(UpdateUi);
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        DispatcherQueue.TryEnqueue(ApplyLanguage);
    }

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("dashboard.title");
        SubtitleText.Text = Loc.T("dashboard.subtitle");
        QuickTitle.Text = Loc.T("dashboard.quick");
        DeviceTitle.Text = Loc.T("dashboard.device");
        ConnectionTitle.Text = Loc.IsArabic ? "الاتصال" : "Connection";
        RefreshText.Text = Loc.IsArabic ? "تحديث" : "Refresh";
        BackupText.Text = Loc.IsArabic ? "نسخ احتياطي" : "Backup now";
        BackupInfoText.Text = "";
        FlowDirection = Loc.FlowDirection;
    }

    private void UpdateUi()
    {
        var state = _device.State;
        var page = _device.Page;
        bool connected = _device.IsConnected;
        bool demo = _device.IsDemo;

        PreviewModeText.Text = demo
            ? Loc.T("status.demo")
            : connected
                ? LinkText(state)
                : Loc.T("status.disconnected");

        if (page is not null)
        {
            bool showColors = page.CustomFlag || page.Effect == 19;
            Preview.SetColors(showColors ? _device.Rgb : null, showColors);

            var (light, speed, color) = page.CurrentLighting();
            _suppressBrightness = true;
            BrightnessSlider.Value = Math.Clamp(light, ConfigPage.MinBrightness, ConfigPage.MaxBrightness);
            _suppressBrightness = false;
            BrightnessText.Text = light.ToString();

            string effect = EffectName(page).Replace('_', ' ');
            EffectText.Text = effect;
            EffectValue.Text = effect;
            var effectDirection = HasArabic(effect) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            EffectText.FlowDirection = effectDirection;
            EffectValue.FlowDirection = effectDirection;

            int sleepIndex = Array.IndexOf(_device.Profile.SleepHwValues, page.SleepHw);
            SleepValue.Text = sleepIndex >= 0
                ? $"{_device.Profile.SleepUiSeconds[sleepIndex] / 60.0:0.#} min"
                : "—";
        }

        if (connected && state.BatteryPercent >= 0)
        {
            BatteryRing.IsActive = true;
            BatteryRing.IsIndeterminate = false;
            BatteryRing.Value = state.BatteryPercent;
            BatteryPercentText.Text = $"{state.BatteryPercent}%";
            BatteryCaptionText.Text = Loc.T("common.battery");
        }
        else
        {
            BatteryRing.IsActive = false;
            BatteryPercentText.Text = "—";
            BatteryCaptionText.Text = connected
                ? (Loc.IsArabic ? "البطارية · Fn+Alt" : "Battery · Fn+Alt")
                : Loc.T("common.battery");
        }

        ToolTipService.SetToolTip(BatteryRing,
            connected && state.BatteryPercent < 0
                ? (Loc.IsArabic
                    ? "لوحة المفاتيح لا ترسل نسبة البطارية. اضغط Fn+Alt لعرضها على الصف الرقمي."
                    : "This keyboard does not report battery to the PC. Press Fn+Alt to show it on the number row.")
                : null);

        PowerStateText.Text = state.PowerSource switch
        {
            "charging" => Loc.IsArabic ? "قيد الشحن" : "Charging",
            "battery" => Loc.IsArabic ? "بطارية" : "Battery",
            "usb" => Loc.IsArabic ? "USB" : "USB powered",
            "bluetooth" => Loc.IsArabic
                ? "بلوتوث (البطارية غير متاحة؛ استخدم Fn+Alt)"
                : "Bluetooth (battery not reported; use Fn+Alt)",
            "wireless-link" => Loc.IsArabic
                ? "وصلة 2.4G (البطارية غير متاحة؛ استخدم Fn+Alt)"
                : "2.4G link (battery not reported; use Fn+Alt)",
            "demo" => Loc.IsArabic ? "وضع العرض" : "Demo mode",
            _ => "—",
        };

        DeviceNameText.Text = _device.Profile.DisplayName;
        IdentityText.Text = string.IsNullOrEmpty(state.IdentityHex) ? "Identity —" : $"Identity {state.IdentityHex}";
        ConnectionValue.Text = demo
            ? Loc.T("status.demo")
            : connected
                ? LinkText(state)
                : Loc.T("status.disconnected");
        FirmwareValue.Text = _device.Profile.Model == "K681MG-RGB-PRO" ? "24" : "—";

        if (!string.IsNullOrEmpty(state.Error))
        {
            ErrorBar.Severity = InfoBarSeverity.Error;
            ErrorBar.Message = state.Error;
            ErrorBar.IsOpen = true;
        }
        else if (!connected && !demo)
        {
            ErrorBar.Severity = InfoBarSeverity.Error;
            ErrorBar.Message = Loc.IsArabic
                ? "لم يتم العثور على لوحة المفاتيح. وصّل كابل USB أو مستقبل 2.4G."
                : "Keyboard not found. Connect the USB cable or the 2.4G receiver.";
            ErrorBar.IsOpen = true;
        }
        else if (connected && page is null)
        {
            ErrorBar.Severity = InfoBarSeverity.Error;
            ErrorBar.Message = _device.IsReading
                ? (Loc.IsArabic ? "جارٍ قراءة إعدادات لوحة المفاتيح…" : "Reading the keyboard configuration…")
                : _device.Device is not null
                    ? (Loc.IsArabic
                        ? "لم يتم تحميل الإعدادات. اضغط تحديث لقراءتها."
                        : "Configuration not loaded. Click Refresh to read it.")
                    : Loc.IsArabic
                        ? "لوحة المفاتيح متصلة عبر البلوتوث ولكنها نائمة. اضغط أي مفتاح أو أعد الاتصال."
                        : "Keyboard is connected over Bluetooth but idle. Press a key on it, or use Reconnect.";
            ErrorBar.IsOpen = true;
        }
        else if (connected && _device.Device is null)
        {
            ErrorBar.Severity = InfoBarSeverity.Warning;
            ErrorBar.Message = Loc.IsArabic
                ? "لوحة المفاتيح متصلة عبر البلوتوث ولكنها نائمة. اضغط أي مفتاح أو أعد الاتصال."
                : "Keyboard is connected over Bluetooth but idle. Press a key on it, or use Reconnect.";
            ErrorBar.IsOpen = true;
        }
        else if (connected && page is not null && !_device.PageIsFresh)
        {
            ErrorBar.Severity = InfoBarSeverity.Warning;
            ErrorBar.Message = Loc.T("status.cachedSettings");
            ErrorBar.IsOpen = true;
        }
        else
        {
            ErrorBar.IsOpen = false;
        }
    }

    private string EffectName(ConfigPage page)
    {
        if (page.Effect == 0) return Loc.IsArabic ? "إيقاف" : "Off";
        if (page.CustomFlag || page.Effect == 19) return Loc.IsArabic ? "تأثير مخصص" : "Self-define";
        var effect = _device.Profile.EffectByUi(page.Effect);
        return effect?.Name ?? $"Effect {page.Effect}";
    }

    private static string LinkText(DeviceState state) =>
        state.IsBluetooth
            ? Loc.T("status.bluetooth")
            : state.IsWireless
                ? Loc.T("status.wireless")
                : Loc.T("status.wired");

    private static bool HasArabic(string? text) =>
        text is not null && text.Any(c => c >= 0x0600 && c <= 0x06FF);

    private async void EffectButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !int.TryParse(button.Tag?.ToString(), out int ui))
            return;
        await RunAsync(() => _device.SetEffectAsync(ui));
    }

    private async void PerKeyButton_Click(object sender, RoutedEventArgs e)
    {
        App.MainWindow?.NavigateTo("PerKey");
        await Task.CompletedTask;
    }

    private void OpenSettingsButton_Click(object sender, RoutedEventArgs e) => App.MainWindow?.NavigateTo("Settings");

    private void BrightnessSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_suppressBrightness) return;
        _pendingBrightness = (int)Math.Round(e.NewValue);
        BrightnessText.Text = _pendingBrightness.ToString();
        _brightnessTimer ??= DispatcherQueue.CreateTimer();
        _brightnessTimer.Interval = TimeSpan.FromMilliseconds(450);
        _brightnessTimer.IsRepeating = false;
        _brightnessTimer.Tick -= BrightnessTimer_Tick;
        _brightnessTimer.Tick += BrightnessTimer_Tick;
        _brightnessTimer.Start();
    }

    private async void BrightnessTimer_Tick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        await RunAsync(() => _device.SetBrightnessAsync(_pendingBrightness));
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshButton.IsEnabled = false;
        try
        {
            await _device.RefreshAsync(force: true, fast: true);
            UpdateUi();
            var page = _device.Page;
            if (page is not null && (page.CustomFlag || page.Effect == 19) && _device.Rgb is null)
                _ = LoadRgbAfterRefreshAsync();
        }
        finally
        {
            RefreshButton.IsEnabled = true;
        }
    }

    private async Task LoadRgbAfterRefreshAsync()
    {
        try { await _device.RefreshAsync(loadRgb: true); } catch { }
        UpdateUi();
    }

    private async void BackupButton_Click(object sender, RoutedEventArgs e)
    {
        BackupButton.IsEnabled = false;
        try
        {
            var dir = await _device.BackupAsync();
            BackupInfoText.Text = dir is null
                ? (Loc.IsArabic ? "النسخ الاحتياطي غير متاح في وضع العرض." : "Backup is not available in demo mode.")
                : (Loc.IsArabic ? $"تم حفظ نسخة احتياطية في {dir}" : $"Snapshot saved to {dir}");
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            BackupButton.IsEnabled = true;
        }
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            UpdateUi();
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
    }
}
