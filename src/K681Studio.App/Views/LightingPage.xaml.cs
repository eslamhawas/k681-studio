using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Windows.UI;

namespace K681Studio.App.Views;

public sealed partial class LightingPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private DispatcherQueueTimer? _sliderTimer;
    private SliderKind _pendingKind;
    private int _pendingValue;
    private bool _suppress;

    private enum SliderKind { None, Brightness, Speed }

    public LightingPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Loc.LanguageChanged += OnLanguageChanged;
        BuildEffects();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _device.Changed += OnDeviceChanged;
        ApplyLanguage();
        UpdateUi();
        try { await _device.RefreshAsync(loadRgb: true); } catch { }
        UpdateUi();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _device.Changed -= OnDeviceChanged;
        Loc.LanguageChanged -= OnLanguageChanged;
        _sliderTimer?.Stop();
    }

    private void OnDeviceChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(UpdateUi);
    private void OnLanguageChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(ApplyLanguage);

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("lighting.title");
        SubtitleText.Text = Loc.T("lighting.subtitle");
        EffectsTitle.Text = Loc.T("lighting.effects");
        PreviewTitle.Text = Loc.T("lighting.preview");
        BrightnessLabel.Text = Loc.T("common.brightness");
        SpeedLabel.Text = Loc.T("common.speed");
        ColorLabel.Text = Loc.T("common.color");
        PerKeyButton.Content = Loc.T("lighting.openperkey");
        FlowDirection = Loc.FlowDirection;
    }

    private void BuildEffects()
    {
        var items = new List<EffectItem>();
        foreach (var effect in _device.Profile.Effects)
        {
            var accent = effect.Ui switch
            {
                1 => "#FF3B30",
                2 => "#FF9F0A",
                3 => "#5E5CE6",
                4 => "#30D158",
                5 => "#64D2FF",
                6 => "#BF5AF2",
                7 => "#FFD60A",
                8 => "#FFFFFF",
                9 => "#8E8E93",
                10 => "#30D158",
                11 => "#FF2D55",
                12 => "#FF9F0A",
                13 => "#64D2FF",
                14 => "#BF5AF2",
                15 => "#FFD60A",
                16 => "#5E5CE6",
                17 => "#FF375F",
                18 => "#FF9F0A",
                19 => "#E10600",
                _ => "#5B6472",
            };
            items.Add(new EffectItem
            {
                Ui = effect.Ui,
                Name = effect.Name.Replace('_', ' '),
                Description = effect.IsCustom
                    ? (Loc.IsArabic ? "ألوان مخصصة لكل مفتاح" : "Per-key custom colors")
                    : effect.IsOff
                        ? (Loc.IsArabic ? "إيقاف الإضاءة" : "Lighting off")
                        : (Loc.IsArabic ? $"تأثير الجهاز {effect.Hw}" : $"Firmware effect {effect.Hw}"),
                Accent = new SolidColorBrush(ParseColor(accent)),
            });
        }
        EffectList.ItemsSource = items;
    }

    private static Color ParseColor(string hex)
    {
        hex = hex.TrimStart('#');
        return Color.FromArgb(255,
            Convert.ToByte(hex[..2], 16),
            Convert.ToByte(hex.Substring(2, 2), 16),
            Convert.ToByte(hex.Substring(4, 2), 16));
    }

    private void UpdateUi()
    {
        var page = _device.Page;
        if (page is null) return;

        bool custom = page.CustomFlag || page.Effect == 19;
        Preview.SetColors(custom ? _device.Rgb : null, custom);
        PreviewEffectText.Text = custom
            ? (Loc.IsArabic ? "مخصص" : "Self-define")
            : page.Effect == 0
                ? (Loc.IsArabic ? "إيقاف" : "Off")
                : _device.Profile.EffectByUi(page.Effect)?.Name.Replace('_', ' ') ?? "—";

        var (light, speed, color) = page.CurrentLighting();
        _suppress = true;
        BrightnessSlider.Value = Math.Clamp(light, ConfigPage.MinBrightness, ConfigPage.MaxBrightness);
        SpeedSlider.Value = Math.Clamp(speed, 0, 4);
        BrightnessValue.Text = light.ToString();
        SpeedValue.Text = speed.ToString();
        _suppress = false;

        int ui = custom ? 19 : page.Effect == 0 ? 20 : page.Effect;
        var selected = (EffectList.ItemsSource as List<EffectItem>)?.FirstOrDefault(e => e.Ui == ui);
        if (selected is not null && EffectList.SelectedItem != selected)
        {
            _suppress = true;
            EffectList.SelectedItem = selected;
            _suppress = false;
        }

        if (!string.IsNullOrEmpty(_device.State.Error))
        {
            ErrorBar.Message = _device.State.Error;
            ErrorBar.IsOpen = true;
        }
        else
        {
            ErrorBar.IsOpen = false;
        }
    }

    private async void EffectList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || EffectList.SelectedItem is not EffectItem item) return;
        await RunAsync(() => _device.SetEffectAsync(item.Ui));
    }

    private void BrightnessSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_suppress) return;
        BrightnessValue.Text = ((int)e.NewValue).ToString();
        Schedule(SliderKind.Brightness, (int)Math.Round(e.NewValue));
    }

    private void SpeedSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_suppress) return;
        SpeedValue.Text = ((int)e.NewValue).ToString();
        Schedule(SliderKind.Speed, (int)Math.Round(e.NewValue));
    }

    private void Schedule(SliderKind kind, int value)
    {
        _pendingKind = kind;
        _pendingValue = value;
        _sliderTimer ??= DispatcherQueue.CreateTimer();
        _sliderTimer.Interval = TimeSpan.FromMilliseconds(420);
        _sliderTimer.IsRepeating = false;
        _sliderTimer.Tick -= SliderTimer_Tick;
        _sliderTimer.Tick += SliderTimer_Tick;
        _sliderTimer.Start();
    }

    private async void SliderTimer_Tick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        if (_pendingKind == SliderKind.Brightness)
            await RunAsync(() => _device.SetBrightnessAsync(_pendingValue));
        else if (_pendingKind == SliderKind.Speed)
            await RunAsync(() => _device.SetSpeedAsync(_pendingValue));
    }

    private async void Swatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && int.TryParse(b.Tag?.ToString(), out int color))
            await RunAsync(() => _device.SetColorAsync(color));
    }

    private void PerKeyButton_Click(object sender, RoutedEventArgs e) => App.MainWindow?.NavigateTo("PerKey");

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

    public sealed class EffectItem
    {
        public int Ui { get; set; }
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public SolidColorBrush Accent { get; set; } = new(Colors.Gray);
    }
}
