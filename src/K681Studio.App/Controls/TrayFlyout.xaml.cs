using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace K681Studio.App.Controls;

public sealed partial class TrayFlyout : UserControl
{
    private readonly DeviceService _device = DeviceService.Current;
    private readonly ProfileService _profiles = ProfileService.Current;
    private bool _suppress;
    private bool _lightingToggleSuppress;
    private int _lastEffectUi;
    private DispatcherQueueTimer? _statusTimer;
    private bool _statusActive;
    private string _statusMessage = "";
    private InfoBarSeverity _statusSeverity = InfoBarSeverity.Informational;

    public event EventHandler? OpenRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? ExitRequested;
    public event EventHandler? ManageProfilesRequested;

    public TrayFlyout()
    {
        InitializeComponent();
        _device.Changed += OnDeviceChanged;
        _profiles.Changed += OnProfilesChanged;
        KnobRouter.Current.MediaModeChanged += OnMediaModeChanged;
        Loaded += (_, _) => Refresh();
    }

    public void Refresh()
    {
        var state = _device.State;
        bool connected = _device.IsConnected;
        bool demo = _device.IsDemo;

        BrandText.Text = Loc.T("app.name");
        ProfilesTitleText.Text = Loc.T("nav.profiles");
        ManageButton.Content = Loc.T("flyout.manage");
        ProfileBox.PlaceholderText = Loc.T("flyout.noProfiles");
        LightingTitleText.Text = Loc.T("lighting.title");
        BrightnessLabel.Text = Loc.T("common.brightness");
        SpeedLabel.Text = Loc.T("common.speed");
        NextButton.Content = Loc.T("lighting.next");
        MediaTitleText.Text = Loc.T("flyout.media");
        OpenButton.Content = Loc.T("flyout.open");
        SettingsButton.Content = Loc.T("nav.settings");
        ExitButton.Content = Loc.T("flyout.exit");

        DeviceText.Text = _statusActive ? _statusMessage : _device.Profile.DisplayName;
        UpdateDeviceTextStyle();
        LinkText.Text = demo
            ? Loc.T("flyout.demo")
            : connected
                ? (state.IsBluetooth ? Loc.T("status.bluetoothShort") : state.IsWireless ? "2.4G" : "USB")
                : Loc.T("flyout.offline");
        LinkDot.Fill = (Brush)Application.Current.Resources[
            demo ? "AppWarningBrush" : connected ? "AppSuccessBrush" : "AppTextSecondaryBrush"];
        NoProfilesText.Text = Loc.T("flyout.noProfilesHint");

        var page = _device.Page;
        bool ready = demo || (_device.Device is not null && page is not null);
        bool idle = connected && state.IsBluetooth && _device.Device is null;
        bool lightingOn = page is not null && page.Effect != 0;
        bool custom = page is not null && (page.CustomFlag || page.Effect == 19);
        bool hasSpeed = lightingOn && !custom;

        _lightingToggleSuppress = true;
        LightingToggle.IsEnabled = ready;
        LightingToggle.IsOn = lightingOn;
        _lightingToggleSuppress = false;

        NextButton.IsEnabled = ready;
        DimButton.IsEnabled = ready && lightingOn;
        BrightButton.IsEnabled = ready && lightingOn;
        SpeedDownButton.IsEnabled = ready && hasSpeed;
        SpeedUpButton.IsEnabled = ready && hasSpeed;

        if (page is not null)
        {
            int currentUi = custom ? 19 : page.Effect;
            if (currentUi != 0)
                _lastEffectUi = currentUi;

            var effect = custom
                ? Loc.T("lighting.selfdefine")
                : page.Effect == 0
                    ? Loc.T("lighting.off")
                    : _device.Profile.EffectByUi(page.Effect)?.Name.Replace('_', ' ') ?? "—";
            EffectText.Text = idle
                ? $"{effect} · {Loc.T("status.sleeping")}"
                : effect;
            EffectText.FlowDirection = HasArabic(EffectText.Text)
                ? FlowDirection.RightToLeft
                : FlowDirection.LeftToRight;

            var (light, speed, _) = page.CurrentLighting();
            BrightnessValueText.Text = light.ToString();
            SpeedValueText.Text = custom ? "—" : speed.ToString();
        }
        else
        {
            EffectText.Text = _device.IsReading
                ? Loc.T("status.reading")
                : _device.Device is not null
                    ? Loc.T("status.notLoaded")
                    : connected && state.IsBluetooth
                        ? Loc.T("status.sleeping")
                        : Loc.T("flyout.noDevice");
            EffectText.FlowDirection = HasArabic(EffectText.Text)
                ? FlowDirection.RightToLeft
                : FlowDirection.LeftToRight;
            BrightnessValueText.Text = "—";
            SpeedValueText.Text = "—";
        }

        _suppress = true;
        var items = _profiles.Profiles.ToList();
        bool hasProfiles = items.Count > 0;
        ProfileBox.ItemsSource = items;
        ProfileBox.IsEnabled = hasProfiles;
        ProfileBox.Visibility = hasProfiles ? Visibility.Visible : Visibility.Collapsed;
        NoProfilesText.Visibility = hasProfiles ? Visibility.Collapsed : Visibility.Visible;
        ProfileBox.SelectedItem = items.FirstOrDefault(p => p.Id == _profiles.ActiveProfileId);
        MediaToggle.IsOn = KnobRouter.Current.IsMediaMode;
        _suppress = false;

        bool wireless = _device.Device?.Link.Kind == "wireless";
        var active = _profiles.ActiveProfile;
        bool hasUsbOnly = active is not null && (active.MatricesCaptured || active.RgbCaptured || active.MacrosCaptured);
        if (wireless && hasUsbOnly)
            ShowStatus(Loc.T("flyout.wirelessNote"), InfoBarSeverity.Warning);

        FlowDirection = Loc.FlowDirection;
    }

    private void OnDeviceChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(Refresh);
    private void OnProfilesChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(Refresh);

    private void OnMediaModeChanged(bool active) => DispatcherQueue.TryEnqueue(() =>
    {
        _suppress = true;
        MediaToggle.IsOn = active;
        _suppress = false;
    });

    private async void ProfileBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || ProfileBox.SelectedItem is not AppProfile profile) return;
        try
        {
            var result = await _profiles.ApplyAsync(profile, _device);
            ShowStatus(result.Message, result.Partial ? InfoBarSeverity.Warning : InfoBarSeverity.Success);
            Refresh();
        }
        catch (Exception ex) { ShowStatus(ex.Message, InfoBarSeverity.Error); }
    }

    private async void LightingToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_suppress || _lightingToggleSuppress) return;
        if (_device.Page is null) return;

        if (LightingToggle.IsOn)
        {
            int ui = _lastEffectUi != 0
                ? _lastEffectUi
                : _device.Profile.Effects.FirstOrDefault(x => !x.IsOff)?.Ui ?? 1;
            await RunAsync(() => _device.SetEffectFastAsync(ui));
        }
        else
        {
            await RunAsync(() => _device.SetEffectFastAsync(20));
        }
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        var page = _device.Page;
        if (page is null) return;
        int current = page.CustomFlag ? 19 : page.Effect;
        if (current == 0) current = 20;
        var effects = _device.Profile.Effects.OrderBy(x => x.Ui).ToList();
        if (effects.Count == 0) return;
        int index = effects.FindIndex(x => x.Ui == current);
        int next = effects[(index + 1 + effects.Count) % effects.Count].Ui;
        await RunAsync(() => _device.SetEffectFastAsync(next));
    }

    private async void DimButton_Click(object sender, RoutedEventArgs e) => await ChangeBrightnessAsync(-1);
    private async void BrightButton_Click(object sender, RoutedEventArgs e) => await ChangeBrightnessAsync(+1);

    private async Task ChangeBrightnessAsync(int delta)
    {
        var page = _device.Page;
        if (page is null) return;
        int value = Math.Clamp(
            page.CurrentLighting().Light + delta,
            ConfigPage.MinBrightness,
            ConfigPage.MaxBrightness);
        await RunAsync(() => _device.SetBrightnessFastAsync(value));
    }

    private async void SpeedDownButton_Click(object sender, RoutedEventArgs e) => await ChangeSpeedAsync(-1);
    private async void SpeedUpButton_Click(object sender, RoutedEventArgs e) => await ChangeSpeedAsync(+1);

    private async Task ChangeSpeedAsync(int delta)
    {
        var page = _device.Page;
        if (page is null) return;
        int value = Math.Clamp(page.CurrentLighting().Speed + delta, 0, 4);
        await RunAsync(() => _device.SetSpeedAsync(value));
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            ShowStatus(Loc.T("common.applied"), InfoBarSeverity.Success);
            Refresh();
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, InfoBarSeverity.Error);
        }
    }

    private void MediaToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_suppress) return;
        KnobRouter.Current.SetMediaMode(MediaToggle.IsOn);
    }

    private void OpenButton_Click(object sender, RoutedEventArgs e) => OpenRequested?.Invoke(this, EventArgs.Empty);
    private void SettingsButton_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke(this, EventArgs.Empty);
    private void ExitButton_Click(object sender, RoutedEventArgs e) => ExitRequested?.Invoke(this, EventArgs.Empty);
    private void ManageButton_Click(object sender, RoutedEventArgs e) => ManageProfilesRequested?.Invoke(this, EventArgs.Empty);

    private void ShowStatus(string message, InfoBarSeverity severity)
    {
        _statusActive = true;
        _statusMessage = message;
        _statusSeverity = severity;
        _statusTimer ??= DispatcherQueue.CreateTimer();
        _statusTimer.Interval = TimeSpan.FromSeconds(3.5);
        _statusTimer.IsRepeating = false;
        _statusTimer.Tick -= OnStatusTimerTick;
        _statusTimer.Tick += OnStatusTimerTick;
        _statusTimer.Start();

        DeviceText.Text = message;
        UpdateDeviceTextStyle();
    }

    private void OnStatusTimerTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        _statusActive = false;
        _statusMessage = "";
        Refresh();
    }

    private void UpdateDeviceTextStyle()
    {
        if (_statusActive)
        {
            DeviceText.Opacity = 1;
            DeviceText.Foreground = StatusBrush(_statusSeverity);
            ToolTipService.SetToolTip(DeviceText, _statusMessage);
            DeviceText.FlowDirection = HasArabic(_statusMessage)
                ? FlowDirection.RightToLeft
                : FlowDirection.LeftToRight;
        }
        else
        {
            DeviceText.Opacity = 0.62;
            DeviceText.Foreground = (Brush)Application.Current.Resources["AppTextBrush"];
            ToolTipService.SetToolTip(DeviceText, null);
            DeviceText.FlowDirection = FlowDirection.LeftToRight;
        }
    }

    private static bool HasArabic(string? text) =>
        text is not null && text.Any(c => c >= 0x0600 && c <= 0x06FF);

    private static Brush StatusBrush(InfoBarSeverity severity)
    {
        var key = severity switch
        {
            InfoBarSeverity.Success => "AppSuccessBrush",
            InfoBarSeverity.Warning => "AppWarningBrush",
            InfoBarSeverity.Error => "AppAccentBrush",
            _ => "AppTextSecondaryBrush",
        };
        return Application.Current.Resources.TryGetValue(key, out var brush) && brush is Brush b
            ? b
            : (Brush)Application.Current.Resources["AppTextSecondaryBrush"];
    }
}
