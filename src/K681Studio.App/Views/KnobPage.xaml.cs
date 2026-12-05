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
        _loading = false;
        KnobRouter.Current.MediaModeChanged += OnMediaModeChanged;
        Loc.LanguageChanged += (_, _) => ApplyLanguage();
        ApplyLanguage();
        UpdateMediaModeUi(KnobRouter.Current.IsMediaMode);
    }

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("knob.title");
        SubtitleText.Text = Loc.T("knob.subtitle");
        FlowDirection = Loc.FlowDirection;
        GestureNote.Text = Loc.IsArabic
            ? "الوضع العادي: النقر يكتم الصوت، والنقر المزدوج يدخل وضع الوسائط. في وضع الوسائط: النقر يشغل/يوقف، تدوير يمين = التالي، تدوير يسار = السابق، النقر المزدوج للخروج. يعمل المراقب فقط أثناء فتح التطبيق."
            : "Normal: click mutes, double-click enters media mode. Media mode: click plays/pauses, turn right = next, turn left = previous, double-click exits. The watcher runs only while the app is open.";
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
    }

    private void UpdateStatus() => UpdateMediaModeUi(KnobRouter.Current.IsMediaMode);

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

    private void MediaModeButton_Click(object sender, RoutedEventArgs e) => KnobRouter.Current.ToggleMediaMode();

    private void OpenKeymap_Click(object sender, RoutedEventArgs e) => App.MainWindow?.NavigateTo("Keymap");
}
