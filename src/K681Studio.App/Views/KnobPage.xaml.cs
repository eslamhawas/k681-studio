using K681Studio.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace K681Studio.App.Views;

public sealed partial class KnobPage : Page
{
    private readonly AppSettings _settings = AppSettings.Load();
    private bool _loading;

    public KnobPage()
    {
        InitializeComponent();
        _loading = true;
        DoublePressToggle.IsOn = _settings.KnobDoublePress;
        SinglePressToggle.IsOn = _settings.KnobSinglePressMutes;
        AutoExitToggle.IsOn = _settings.KnobMediaAutoExit;
        TimeoutBox.Value = Math.Clamp(_settings.KnobMediaTimeoutSeconds, 5, 3600);
        DoubleWindowBox.Value = Math.Clamp(_settings.KnobDoublePressWindowMs, 150, 600);
        _loading = false;

        KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
        KnobRouter.Current.AutoExitEnabled = _settings.KnobMediaAutoExit;
        KnobRouter.Current.ModeTimeoutSeconds = _settings.KnobMediaTimeoutSeconds;
        KnobRouter.Current.DoublePressWindowMs = _settings.KnobDoublePressWindowMs;

        KnobRouter.Current.MediaModeChanged += OnMediaModeChanged;
        Loc.LanguageChanged += (_, _) => ApplyLanguage();
        ApplyLanguage();
        UpdateMediaModeUi(KnobRouter.Current.IsMediaMode);
        UpdateTimeoutControls();
    }

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("knob.title");
        SubtitleText.Text = Loc.T("knob.subtitle");
        FlowDirection = Loc.FlowDirection;
        DoublePressToggle.Header = Loc.IsArabic
            ? "النقر المزدوج = وضع الوسائط"
            : "Double-press = media mode";
        SinglePressToggle.Header = Loc.IsArabic
            ? "النقر المفرد يكتم الصوت في الوضع العادي"
            : "Single press mutes in normal mode";
        AutoExitToggle.Header = Loc.T("knob.autoExit");
        TimeoutLabel.Text = Loc.T("knob.timeout");
        DoubleWindowLabel.Text = Loc.T("knob.doubleWindow");
        AutoExitHint.Text = Loc.T("knob.autoExitHint");
        RestartButton.Content = Loc.T("knob.restart");
        ElevatedNote.Text = Loc.T("knob.elevatedNote");
        GesturesTitle.Text = Loc.T("knob.gestures");
        RotaryTitle.Text = Loc.T("knob.rotary");
        PressMuteText.Text = Loc.T("knob.pressMute");
        WhatWorksTitle.Text = Loc.T("knob.whatWorks");
        WhatWorksText.Text = Loc.T("knob.whatWorksText");
        OpenKeymapButton.Content = Loc.T("knob.openKeymap");
        GestureNote.Text = Loc.T("knob.gestureNote");
        UpdateStatus();
        UpdateMediaModeUi(KnobRouter.Current.IsMediaMode);
    }

    private void OnMediaModeChanged(bool active)
    {
        DispatcherQueue.TryEnqueue(() => UpdateMediaModeUi(active));
    }

    private void UpdateMediaModeUi(bool active)
    {
        MediaModeStatus.Text = Loc.IsArabic
            ? $"وضع الوسائط: {(active ? "مفعّل" : "متوقف")}"
            : $"Media mode: {(active ? "On" : "Off")}";
        MediaModeButton.Content = active
            ? (Loc.IsArabic ? "الخروج من وضع الوسائط" : "Exit media mode")
            : (Loc.IsArabic ? "دخول وضع الوسائط" : "Enter media mode");
        RouterStatus.Text = KnobRouter.Current.IsRunning
            ? (Loc.IsArabic ? "نشط" : "Active")
            : (Loc.IsArabic ? "متوقف" : "Off");
        RestartButton.IsEnabled = DoublePressToggle.IsOn;
    }

    private void UpdateStatus() => UpdateMediaModeUi(KnobRouter.Current.IsMediaMode);

    private void UpdateTimeoutControls()
    {
        bool autoExit = AutoExitToggle.IsOn;
        TimeoutBox.IsEnabled = autoExit;
        TimeoutLabel.Opacity = autoExit ? 1 : 0.5;
    }

    private void DoublePressToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.KnobDoublePress = DoublePressToggle.IsOn;
        _settings.Save();
        KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
        if (DoublePressToggle.IsOn)
        {
            if (!KnobRouter.Current.Start())
                DoublePressToggle.IsOn = false;
        }
        else
        {
            KnobRouter.Current.Stop();
        }
        UpdateStatus();
    }

    private void SinglePressToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.KnobSinglePressMutes = SinglePressToggle.IsOn;
        _settings.Save();
        KnobRouter.Current.SinglePressMutes = SinglePressToggle.IsOn;
    }

    private void AutoExitToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.KnobMediaAutoExit = AutoExitToggle.IsOn;
        _settings.Save();
        KnobRouter.Current.AutoExitEnabled = AutoExitToggle.IsOn;
        KnobRouter.Current.RefreshModeTimeout();
        UpdateTimeoutControls();
    }

    private void TimeoutBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_loading || double.IsNaN(args.NewValue)) return;
        int seconds = Math.Clamp((int)Math.Round(args.NewValue), 5, 3600);
        if (Math.Abs(args.NewValue - seconds) > 0.001)
        {
            _loading = true;
            sender.Value = seconds;
            _loading = false;
        }
        _settings.KnobMediaTimeoutSeconds = seconds;
        _settings.Save();
        KnobRouter.Current.ModeTimeoutSeconds = seconds;
        KnobRouter.Current.RefreshModeTimeout();
    }

    private void DoubleWindowBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_loading || double.IsNaN(args.NewValue)) return;
        int milliseconds = Math.Clamp((int)Math.Round(args.NewValue), 150, 600);
        if (Math.Abs(args.NewValue - milliseconds) > 0.001)
        {
            _loading = true;
            sender.Value = milliseconds;
            _loading = false;
        }
        _settings.KnobDoublePressWindowMs = milliseconds;
        _settings.Save();
        KnobRouter.Current.DoublePressWindowMs = milliseconds;
    }

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        KnobRouter.Current.RestartHook();
        UpdateMediaModeUi(KnobRouter.Current.IsMediaMode);
    }

    private void MediaModeButton_Click(object sender, RoutedEventArgs e) => KnobRouter.Current.ToggleMediaMode();

    private void OpenKeymap_Click(object sender, RoutedEventArgs e) => App.MainWindow?.NavigateTo("Keymap");
}
