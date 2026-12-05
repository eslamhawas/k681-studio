using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace K681Studio.App.Views;

public sealed partial class MusicPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private readonly MusicService _music;
    private bool _suppress;
    private bool _started;
    private bool _wasCustom;
    private int _previousEffect;
    private int _previousBrightness;

    public MusicPage()
    {
        InitializeComponent();
        _music = new MusicService(_device.Profile, _device);
        _music.FrameReady += OnFrameReady;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Loc.LanguageChanged += OnLanguageChanged;
        BuildStyles();
        ApplyLanguage();
        GainSlider.Value = 1;
        SmoothSlider.Value = 2;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _device.Changed += OnDeviceChanged;
        UpdateState();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _device.Changed -= OnDeviceChanged;
        Loc.LanguageChanged -= OnLanguageChanged;
        if (MusicToggle.IsOn)
        {
            _suppress = true;
            MusicToggle.IsOn = false;
            _suppress = false;
            StopMusic(restore: true);
        }
        else if (_music.IsRunning)
        {
            StopMusic(restore: true);
        }
    }

    private void OnDeviceChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(UpdateState);
    private void OnLanguageChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(ApplyLanguage);

    private void BuildStyles()
    {
        string[] names =
        {
            "Audio dance - soft",
            "Dazzling - rock",
            "Clouds rise and snow fly",
            "Light field change - voice",
            "The gurgling stream",
            "Blooming - passion",
            "Pearl falling jade plate",
            "Clouds follow the moon",
            "Mountains and flowing waters",
            "Raining like silk",
        };
        for (int i = 0; i < names.Length; i++)
            StyleBox.Items.Add(new ComboBoxItem { Content = names[i], Tag = i + 1 });
        StyleBox.SelectedIndex = 0;
    }

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.IsArabic ? "تفاعل الموسيقى" : "Music reactive";
        SubtitleText.Text = Loc.IsArabic
            ? "تتفاعل لوحة المفاتيح مع صوت النظام. يتطلب كابل USB."
            : "The keyboard dances to the system audio. USB cable required.";
        PreviewTitle.Text = Loc.IsArabic ? "إطارات مباشرة" : "Live frames";
        GainLabel.Text = Loc.IsArabic ? "التضخيم" : "Gain";
        SmoothLabel.Text = Loc.IsArabic ? "النعومة" : "Smoothness";
        ColorTitle.Text = Loc.IsArabic ? "لون التمييز" : "Accent color";
        FlowDirection = Loc.FlowDirection;
    }

    private void UpdateState()
    {
        bool wired = _device.Device?.Link.Kind == "wired" || _device.IsDemo;
        WiredBar.IsOpen = !wired;
        MusicToggle.IsEnabled = wired;
        if (!wired && MusicToggle.IsOn)
        {
            MusicToggle.IsOn = false;
            StopMusic(restore: true);
        }
        StatusText.Text = _music.IsRunning
            ? (Loc.IsArabic ? "قيد التشغيل" : "Running")
            : (Loc.IsArabic ? "متوقف" : "Stopped");
    }

    private async void MusicToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_suppress) return;
        if (MusicToggle.IsOn)
        {
            try
            {
                if (_device.Device?.Link.Kind != "wired" && !_device.IsDemo)
                    throw new InvalidOperationException("Music-reactive lighting requires the USB cable.");

                var page = _device.Page;
                if (page is not null)
                {
                    _wasCustom = page.CustomFlag;
                    _previousEffect = page.Effect;
                    _previousBrightness = page.CustomBrightness;
                    await _device.ApplyPageAsync(p =>
                    {
                        p.SetCustomFlag(true);
                        p.SetEffect(19);
                    });
                }
                _music.Start();
                _started = true;
                StatusText.Text = Loc.IsArabic ? "قيد التشغيل" : "Running";
            }
            catch (Exception ex)
            {
                MusicToggle.IsOn = false;
                ErrorBar.Message = ex.Message;
                ErrorBar.IsOpen = true;
            }
        }
        else
        {
            StopMusic(restore: true);
        }
    }

    private void StopMusic(bool restore)
    {
        _music.Stop();
        StatusText.Text = Loc.IsArabic ? "متوقف" : "Stopped";
        if (!_started)
            return;
        _started = false;
        if (restore && _device.Page is not null && _device.Device?.Link.Kind == "wired")
        {
            _ = _device.ApplyPageAsync(p =>
            {
                p.SetCustomFlag(_wasCustom);
                p.SetEffect(_previousEffect);
                p.SetCustomBrightness(_previousBrightness);
            });
        }
    }

    private void OnFrameReady(object? sender, RgbColor[] frame)
    {
        DispatcherQueue.TryEnqueue(() => Keyboard.SetColors(frame, true));
    }

    private void StyleBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (StyleBox.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int style))
            _music.Style = style;
    }

    private void GainSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        _music.Gain = e.NewValue;
        GainValue.Text = e.NewValue.ToString("0.00");
    }

    private void SmoothSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        _music.Smoothness = (int)Math.Round(e.NewValue);
        SmoothValue.Text = _music.Smoothness.ToString();
    }

    private void Color_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && double.TryParse(b.Tag?.ToString(), out double hue))
            _music.BaseHue = hue;
    }
}
