using System.Diagnostics;
using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace K681Studio.App.Views;

public sealed partial class ProfilesPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private readonly ProfileService _profiles = ProfileService.Current;
    private AppProfile? _selected;
    private bool _loading;

    public ProfilesPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Loc.LanguageChanged += (_, _) => DispatcherQueue.TryEnqueue(ApplyLanguage);
        ApplyLanguage();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _profiles.Changed += OnProfilesChanged;
        _device.Changed += OnDeviceChanged;
        _profiles.Load();
        RefreshList();
        await _device.RefreshAsync(loadRgb: true, loadMatrix: true);
        UpdateDetails();
    }

    private void OnProfilesChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(RefreshList);
    private void OnDeviceChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(UpdateDetails);

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("profiles.title");
        SubtitleText.Text = Loc.IsArabic
            ? "احفظ الإضاءة وتخطيط المفاتيح والألوان والماكرو، ثم بدّلها من شريط المهام."
            : "Save your lighting, keymap, per-key colors and macros, then switch from the tray.";
        ListTitle.Text = Loc.IsArabic ? "ملفاتك" : "Your profiles";
        NewButton.Content = Loc.IsArabic ? "جديد من الحالي" : "New from current";
        DeleteButton.Content = Loc.IsArabic ? "حذف" : "Delete";
        ApplyButton.Content = Loc.IsArabic ? "تطبيق الملف" : "Apply profile";
        RenameButton.Content = Loc.IsArabic ? "إعادة تسمية" : "Rename";
        ExportButton.Content = Loc.IsArabic ? "تصدير" : "Export";
        ImportButton.Content = Loc.IsArabic ? "استيراد" : "Import";
        BackupTitle.Text = Loc.IsArabic ? "النسخ الاحتياطي" : "Backups";
        BackupButton.Content = Loc.IsArabic ? "نسخ الآن" : "Backup now";
        OpenFolderButton.Content = Loc.IsArabic ? "فتح مجلد النسخ" : "Open backups folder";
        FlowDirection = Loc.FlowDirection;
    }

    private void RefreshList()
    {
        string? selectedId = _selected?.Id;
        var rows = _profiles.Profiles.Select(p => new ProfileRow
        {
            Profile = p,
            Name = p.Name,
            Summary = p.Summary,
            ActiveText = p.Id == _profiles.ActiveProfileId ? "ACTIVE" : "",
        }).ToList();

        _loading = true;
        ProfileList.ItemsSource = null;
        ProfileList.ItemsSource = rows;
        _loading = false;

        var match = rows.FirstOrDefault(r => r.Profile.Id == selectedId);
        if (match is null) match = rows.FirstOrDefault(r => r.Profile.Id == _profiles.ActiveProfileId) ?? rows.FirstOrDefault();
        if (match is not null) ProfileList.SelectedItem = match;
        _selected = match?.Profile;
        UpdateDetails();
    }

    private void ProfileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (ProfileList.SelectedItem is ProfileRow row)
        {
            _selected = row.Profile;
            UpdateDetails();
        }
    }

    private void UpdateDetails()
    {
        bool hasSelection = _selected is not null;
        bool deviceReady = _device.Page is not null || _device.IsDemo;
        ApplyButton.IsEnabled = hasSelection && deviceReady;
        RenameButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
        ExportButton.IsEnabled = hasSelection;
        ImportButton.IsEnabled = true;

        if (!hasSelection)
        {
            SelectedName.Text = "—";
            SelectedSummary.Text = "";
            SelectedDates.Text = "";
            ActiveBadge.Text = "";
            return;
        }

        SelectedName.Text = _selected!.Name;
        SelectedSummary.Text = _selected.Summary;
        SelectedDates.Text = $"Created {_selected.CreatedAt:yyyy-MM-dd} · Modified {_selected.ModifiedAt:yyyy-MM-dd}";
        ActiveBadge.Text = _selected.Id == _profiles.ActiveProfileId
            ? (Loc.IsArabic ? "نشط" : "ACTIVE PROFILE")
            : "";

        bool wireless = _device.Device?.Link.Kind == "wireless";
        WirelessBar.IsOpen = wireless && (_selected.MatricesCaptured || _selected.RgbCaptured || _selected.MacrosCaptured);
    }

    private async void NewButton_Click(object sender, RoutedEventArgs e)
    {
        if (_device.Page is null && !_device.IsDemo)
        {
            ShowError("Connect the keyboard first.");
            return;
        }
        string? name = await AskNameAsync("New profile", $"Profile {_profiles.Profiles.Count + 1}");
        if (name is null) return;
        try
        {
            var profile = await _profiles.CreateFromCurrentAsync(_device, name);
            _selected = profile;
            RefreshList();
            ApplyBar.Severity = InfoBarSeverity.Success;
            ApplyBar.Message = $"Created {profile.Name}.";
            ApplyBar.IsOpen = true;
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private async void RenameButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        string? name = await AskNameAsync("Rename profile", _selected.Name);
        if (string.IsNullOrWhiteSpace(name)) return;
        _profiles.Rename(_selected, name);
        RefreshList();
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        var dialog = new ContentDialog
        {
            Title = "Delete profile?",
            Content = $"“{_selected.Name}” will be removed. Device backups are not affected.",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        _profiles.Delete(_selected);
        _selected = null;
        RefreshList();
    }

    private async void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        ApplyButton.IsEnabled = false;
        try
        {
            var result = await _profiles.ApplyAsync(_selected, _device);
            ApplyBar.Severity = result.Partial ? InfoBarSeverity.Warning : InfoBarSeverity.Success;
            ApplyBar.Message = result.Message;
            ApplyBar.IsOpen = true;
            RefreshList();
        }
        catch (Exception ex) { ShowError(ex.Message); }
        finally { ApplyButton.IsEnabled = true; }
    }

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        try
        {
            var picker = new FileSavePicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));
            picker.SuggestedFileName = _selected.Name;
            picker.FileTypeChoices.Add("K681 profile", new List<string> { ".json" });
            var file = await picker.PickSaveFileAsync();
            if (file is null) return;
            await _profiles.ExportAsync(_selected, file.Path);
            BackupStatus.Text = $"Exported to {file.Path}";
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var picker = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));
            picker.FileTypeFilter.Add(".json");
            var file = await picker.PickSingleFileAsync();
            if (file is null) return;
            var profile = await _profiles.ImportAsync(file.Path);
            _selected = profile;
            RefreshList();
            ApplyBar.Severity = InfoBarSeverity.Success;
            ApplyBar.Message = $"Imported {profile.Name}.";
            ApplyBar.IsOpen = true;
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private async void BackupButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dir = await _device.BackupAsync(includeMacros: true);
            BackupStatus.Text = dir is null ? "Unavailable in demo mode." : $"Snapshot saved to {dir}";
        }
        catch (Exception ex) { ShowError(ex.Message); }
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(BackupStore.Root);
            Process.Start(new ProcessStartInfo { FileName = BackupStore.Root, UseShellExecute = true });
        }
        catch { }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => _profiles.Load();

    private async Task<string?> AskNameAsync(string title, string defaultValue)
    {
        var box = new TextBox { Text = defaultValue, SelectionStart = defaultValue.Length };
        var dialog = new ContentDialog
        {
            Title = title,
            Content = box,
            PrimaryButtonText = Loc.IsArabic ? "حفظ" : "Save",
            CloseButtonText = Loc.IsArabic ? "إلغاء" : "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return null;
        return string.IsNullOrWhiteSpace(box.Text) ? null : box.Text.Trim();
    }

    private void ShowError(string message)
    {
        ErrorBar.Message = message;
        ErrorBar.IsOpen = true;
    }

    public sealed class ProfileRow
    {
        public AppProfile Profile { get; set; } = null!;
        public string Name { get; set; } = "";
        public string Summary { get; set; } = "";
        public string ActiveText { get; set; } = "";
    }
}
