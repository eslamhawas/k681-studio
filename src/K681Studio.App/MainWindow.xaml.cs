using CommunityToolkit.Mvvm.Input;
using H.NotifyIcon.Core;
using K681Studio.App.Services;
using K681Studio.App.Views;
using K681Studio.Core.Device;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using Windows.Graphics;

namespace K681Studio.App;

public sealed partial class MainWindow : Window
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly DeviceService _device = DeviceService.Current;
    private readonly ProfileService _profiles = ProfileService.Current;
    private readonly string? _initialPage;
    private readonly bool _startMinimized;
    private string _currentTag = "Dashboard";
    private bool _forceExit;

    public MainWindow(string? initialPage = null, bool startMinimized = false)
    {
        _initialPage = initialPage;
        _startMinimized = startMinimized;
        InitializeComponent();
        Title = "K681 Studio";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarDragRegion);

        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            RootGrid.Background = (Brush)Application.Current.Resources["AppBackgroundBrush"];
        }

        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(iconPath))
                AppWindow.SetIcon(iconPath);
        }
        catch { }

        AppWindow.Resize(new SizeInt32(1280, 820));
        RootGrid.SizeChanged += (_, _) => UpdateTitleBarInset();
        Activated += (_, _) => UpdateTitleBarInset();
        try
        {
            var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            var work = display.WorkArea;
            AppWindow.Move(new PointInt32(
                Math.Max(0, (work.Width - 1280) / 2),
                Math.Max(0, (work.Height - 820) / 2)));
        }
        catch { }

        Loc.Language = _settings.Language;
        ApplyTheme(_settings.Theme);
        RootGrid.FlowDirection = Loc.FlowDirection;
        Loc.LanguageChanged += (_, _) => ApplyLanguage();
        ApplyLanguage();

        TrayIcon.LeftClickCommand = new RelayCommand(ShowFromTray);
        TrayIcon.DoubleClickCommand = new RelayCommand(ShowFromTray);
        AppWindow.Closing += OnWindowClosing;
        KnobRouter.Current.MediaModeChanged += OnMediaModeChanged;
        _device.Changed += OnDeviceChanged;
        _profiles.Changed += OnProfilesChanged;
        SystemEvents.SessionEnding += OnSessionEnding;
        BuildTrayMenu();

        if (_settings.KnobDoublePress)
        {
            KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
            KnobRouter.Current.Start();
        }

        RootGrid.Loaded += async (_, _) =>
        {
            try { TrayIcon.ForceCreate(); } catch (Exception ex) { App.LogCrash("Tray", ex); }
            UpdateStatus();
            await _device.InitializeAsync();
            UpdateStatus();
            Navigate(_initialPage ?? "Dashboard");
            BuildTrayMenu();
            if (_startMinimized && TrayIcon.IsCreated)
                AppWindow.Hide();
        };

        Closed += (_, _) =>
        {
            SystemEvents.SessionEnding -= OnSessionEnding;
            _device.Changed -= OnDeviceChanged;
            _profiles.Changed -= OnProfilesChanged;
            _device.StopPolling();
            KnobRouter.Current.Dispose();
            try { TrayIcon.Dispose(); } catch { }
        };
    }

    private void OnDeviceChanged(object? sender, EventArgs e) =>
        DispatcherQueue.TryEnqueue(() => { UpdateStatus(); BuildTrayMenu(); });

    private void OnProfilesChanged(object? sender, EventArgs e) =>
        DispatcherQueue.TryEnqueue(BuildTrayMenu);

    private void OnSessionEnding(object sender, SessionEndingEventArgs e) => _forceExit = true;

    private void OnWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_forceExit)
            return;
        if (_settings.CloseToTray && TrayIcon.IsCreated)
        {
            args.Cancel = true;
            AppWindow.Hide();
            if (!_settings.TrayCloseHintShown)
            {
                _settings.TrayCloseHintShown = true;
                _settings.Save();
                ShowTrayNotification("K681 Studio", "Still running in the notification area. Use Exit in the tray menu to quit.");
            }
            return;
        }
        _forceExit = true;
    }

    private void ShowFromTray()
    {
        try
        {
            AppWindow.Show();
            Activate();
        }
        catch { }
    }

    private void OnMediaModeChanged(bool active)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            MediaModePill.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            OsdOverlay.ShowMediaMode(active);
            BuildTrayMenu();
        });
    }

    private void ShowTrayNotification(string title, string message)
    {
        try
        {
            if (TrayIcon.IsCreated)
                TrayIcon.ShowNotification(title, message, NotificationIcon.Info);
        }
        catch { }
    }

    private string T(string en, string ar) => Loc.IsArabic ? ar : en;

    private void BuildTrayMenu()
    {
        if (TrayIcon is null) return;
        var menu = new MenuFlyout();
        var state = _device.State;
        var activeProfile = _profiles.ActiveProfile;

        string link = _device.IsDemo
            ? T("Demo mode", "وضع العرض")
            : _device.IsConnected
                ? (state.IsWireless ? T("2.4G Wireless", "لاسلكي 2.4G") : T("USB Wired", "USB سلكي"))
                : T("Disconnected", "غير متصل");

        menu.Items.Add(new MenuFlyoutItem
        {
            Text = $"{_device.Profile.DisplayName} — {link}",
            IsEnabled = false,
        });
        menu.Items.Add(new MenuFlyoutItem
        {
            Text = activeProfile is null ? T("No profile selected", "لم يتم اختيار ملف") : $"{T("Profile", "الملف")}: {activeProfile.Name}",
            IsEnabled = false,
        });
        menu.Items.Add(new MenuFlyoutSeparator());

        var open = new MenuFlyoutItem { Text = T("Open K681 Studio", "فتح K681 Studio") };
        open.Click += (_, _) => ShowFromTray();
        menu.Items.Add(open);

        var profiles = new MenuFlyoutSubItem { Text = T("Profiles", "الملفات") };
        if (_profiles.Profiles.Count == 0)
        {
            profiles.Items.Add(new MenuFlyoutItem { Text = T("No profiles yet", "لا توجد ملفات بعد"), IsEnabled = false });
        }
        else
        {
            foreach (var profile in _profiles.Profiles)
            {
                var item = new ToggleMenuFlyoutItem
                {
                    Text = profile.Name,
                    IsChecked = profile.Id == _profiles.ActiveProfileId,
                };
                item.Click += async (_, _) => await ApplyProfileFromTrayAsync(profile);
                profiles.Items.Add(item);
            }
        }
        profiles.Items.Add(new MenuFlyoutSeparator());
        var manage = new MenuFlyoutItem { Text = T("Manage profiles…", "إدارة الملفات…") };
        manage.Click += (_, _) =>
        {
            ShowFromTray();
            NavigateTo("Profiles");
        };
        profiles.Items.Add(manage);
        menu.Items.Add(profiles);

        var lighting = new MenuFlyoutSubItem { Text = T("Lighting", "الإضاءة") };
        bool deviceReady = _device.Page is not null || _device.IsDemo;
        var off = new MenuFlyoutItem { Text = T("Off", "إيقاف"), IsEnabled = deviceReady };
        off.Click += async (_, _) => await TrayLightingAsync(() => _device.SetEffectAsync(20));
        lighting.Items.Add(off);
        var next = new MenuFlyoutItem { Text = T("Next effect", "التأثير التالي"), IsEnabled = deviceReady };
        next.Click += async (_, _) => await TrayNextEffectAsync();
        lighting.Items.Add(next);
        var brighter = new MenuFlyoutItem { Text = T("Brightness +", "السطوع +"), IsEnabled = deviceReady };
        brighter.Click += async (_, _) => await TrayBrightnessAsync(+1);
        lighting.Items.Add(brighter);
        var darker = new MenuFlyoutItem { Text = T("Brightness −", "السطوع −"), IsEnabled = deviceReady };
        darker.Click += async (_, _) => await TrayBrightnessAsync(-1);
        lighting.Items.Add(darker);
        lighting.Items.Add(new MenuFlyoutSeparator());
        var openLighting = new MenuFlyoutItem { Text = T("Open lighting…", "فتح الإضاءة…") };
        openLighting.Click += (_, _) =>
        {
            ShowFromTray();
            NavigateTo("Lighting");
        };
        lighting.Items.Add(openLighting);
        menu.Items.Add(lighting);

        var media = new ToggleMenuFlyoutItem
        {
            Text = T("Media mode", "وضع الوسائط"),
            IsChecked = KnobRouter.Current.IsMediaMode,
        };
        media.Click += (_, _) => KnobRouter.Current.ToggleMediaMode();
        menu.Items.Add(media);

        menu.Items.Add(new MenuFlyoutSeparator());
        var settings = new MenuFlyoutItem { Text = T("Settings", "الإعدادات") };
        settings.Click += (_, _) =>
        {
            ShowFromTray();
            NavigateTo("Settings");
        };
        menu.Items.Add(settings);

        var exit = new MenuFlyoutItem { Text = T("Exit", "خروج") };
        exit.Click += (_, _) =>
        {
            _forceExit = true;
            Close();
        };
        menu.Items.Add(exit);

        TrayIcon.ContextFlyout = menu;
        TrayIcon.ToolTipText = $"{_device.Profile.DisplayName} — {link}" +
                               (activeProfile is null ? "" : $"\n{T("Profile", "الملف")}: {activeProfile.Name}");
    }

    private async Task ApplyProfileFromTrayAsync(AppProfile profile)
    {
        try
        {
            var result = await _profiles.ApplyAsync(profile, _device);
            BuildTrayMenu();
            if (result.Partial)
                ShowTrayNotification(T("Profile applied", "تم تطبيق الملف"), result.Message);
        }
        catch (Exception ex)
        {
            ShowTrayNotification(T("Profile error", "خطأ في الملف"), ex.Message);
        }
    }

    private async Task TrayLightingAsync(Func<Task> action)
    {
        try
        {
            await action();
            BuildTrayMenu();
        }
        catch (Exception ex)
        {
            ShowTrayNotification("K681 Studio", ex.Message);
        }
    }

    private async Task TrayNextEffectAsync()
    {
        var page = _device.Page;
        if (page is null) return;
        int current = page.CustomFlag ? 19 : page.Effect;
        if (current == 0) current = 20;
        var effects = _device.Profile.Effects.OrderBy(e => e.Ui).ToList();
        if (effects.Count == 0) return;
        int index = effects.FindIndex(e => e.Ui == current);
        int next = effects[(index + 1 + effects.Count) % effects.Count].Ui;
        await TrayLightingAsync(() => _device.SetEffectAsync(next));
    }

    private async Task TrayBrightnessAsync(int delta)
    {
        var page = _device.Page;
        if (page is null) return;
        int light = Math.Clamp(page.CurrentLighting().Light + delta, 0, 9);
        await TrayLightingAsync(() => _device.SetBrightnessAsync(light));
    }

    private void UpdateTitleBarInset()
    {
        try
        {
            double scale = RootGrid.XamlRoot?.RasterizationScale ?? 1.0;
            double inset = AppWindow.TitleBar.RightInset / Math.Max(0.1, scale) + 10;
            TitleBarActions.Margin = new Thickness(0, 0, inset, 0);
        }
        catch { }
    }

    private void ApplyLanguage()
    {
        RootGrid.FlowDirection = Loc.FlowDirection;
        TitleBar.FlowDirection = FlowDirection.LeftToRight;
        AppTitleText.Text = Loc.T("app.name");
        NavDashboard.Content = Loc.T("nav.dashboard");
        NavLighting.Content = Loc.T("nav.lighting");
        NavPerKey.Content = Loc.T("nav.perkey");
        NavKeymap.Content = Loc.T("nav.keymap");
        NavMacros.Content = Loc.T("nav.macros");
        NavKnob.Content = Loc.T("nav.knob");
        NavMusic.Content = Loc.T("nav.music");
        NavProfiles.Content = Loc.T("nav.profiles");
        NavSettings.Content = Loc.T("nav.settings");
        LanguageButton.Content = Loc.IsArabic ? "EN" : "AR";
        UpdateStatus();
    }

    private void ApplyTheme(string theme)
    {
        RootGrid.RequestedTheme = theme switch
        {
            "Dark" => ElementTheme.Dark,
            "Light" => ElementTheme.Light,
            _ => ElementTheme.Default,
        };
        ThemeButton.Content = new FontIcon
        {
            Glyph = theme == "Light" ? "\uE708" : "\uE706",
            FontSize = 14,
        };
    }

    private void UpdateStatus()
    {
        var service = DeviceService.Current;
        var state = service.State;
        bool connected = service.IsConnected;
        bool demo = service.IsDemo;

        StatusText.Text = demo
            ? Loc.T("status.demo")
            : connected
                ? (state.IsWireless ? Loc.T("status.wireless") : Loc.T("status.wired"))
                : Loc.T("status.disconnected");

        StatusDot.Fill = (Brush)Application.Current.Resources[
            connected ? "AppSuccessBrush" : demo ? "AppWarningBrush" : "AppTextSecondaryBrush"];

        FooterModeText.Text = demo
            ? Loc.T("status.demo")
            : connected
                ? (state.IsWireless ? Loc.T("status.wireless") : Loc.T("status.wired"))
                : Loc.T("status.disconnected");
        FooterDeviceText.Text = service.Profile.DisplayName;
    }

    public void NavigateTo(string tag)
    {
        foreach (var item in Nav.MenuItems.OfType<NavigationViewItem>())
        {
            if (item.Tag is string t && t == tag)
            {
                Nav.SelectedItem = item;
                break;
            }
        }
        Navigate(tag);
    }

    private void Navigate(string tag)
    {
        _currentTag = tag;
        Type? page = tag switch
        {
            "Dashboard" => typeof(DashboardPage),
            "Lighting" => typeof(LightingPage),
            "PerKey" => typeof(PerKeyPage),
            "Keymap" => typeof(KeymapPage),
            "Macros" => typeof(MacrosPage),
            "Knob" => typeof(KnobPage),
            "Music" => typeof(MusicPage),
            "Profiles" => typeof(ProfilesPage),
            "Settings" => typeof(SettingsPage),
            _ => typeof(DashboardPage),
        };
        if (ContentFrame.CurrentSourcePageType != page)
            ContentFrame.Navigate(page);
        _settings.LastPage = tag;
        _settings.Save();
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
            Navigate(tag);
    }

    private void LanguageButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.Language = Loc.IsArabic ? "en" : "ar";
        Loc.Language = _settings.Language;
        _settings.Save();
    }

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.Theme = _settings.Theme switch
        {
            "Default" => "Dark",
            "Dark" => "Light",
            _ => "Default",
        };
        ApplyTheme(_settings.Theme);
        _settings.Save();
    }

    private async void ReconnectButton_Click(object sender, RoutedEventArgs e)
    {
        ReconnectButton.IsEnabled = false;
        try
        {
            DeviceService.Current.StopPolling();
            if (!await DeviceService.Current.TryConnectAsync())
                DeviceService.Current.EnterDemo();
            else
                await DeviceService.Current.RefreshAsync(loadRgb: true, loadMatrix: true);
            UpdateStatus();
            Navigate(_currentTag);
        }
        finally
        {
            ReconnectButton.IsEnabled = true;
        }
    }
}
