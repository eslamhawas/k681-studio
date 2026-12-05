using System.Diagnostics;
using System.Text.Json;
using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace K681Studio.App.Views;

public sealed partial class ProfilesPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private readonly List<SnapshotItem> _items = new();

    public ProfilesPage()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            ApplyLanguage();
            RefreshList();
            await _device.RefreshAsync(loadRgb: true);
            UpdateCurrent();
        };
        Loc.LanguageChanged += (_, _) => ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("profiles.title");
        SubtitleText.Text = Loc.T("profiles.subtitle");
        SnapshotsTitle.Text = Loc.IsArabic ? "النسخ" : "Snapshots";
        CurrentTitle.Text = Loc.IsArabic ? "الحالة الحالية" : "Current state";
        BackupButton.Content = Loc.IsArabic ? "نسخ الآن" : "Backup now";
        ExportButton.Content = Loc.IsArabic ? "تصدير الحالة (JSON)" : "Export current state (JSON)";
        OpenFolderButton.Content = Loc.IsArabic ? "فتح مجلد النسخ" : "Open backups folder";
        NoteTitle.Text = Loc.IsArabic ? "كتابة آمنة" : "Safe writes";
        FlowDirection = Loc.FlowDirection;
    }

    private void RefreshList()
    {
        _items.Clear();
        foreach (var dir in BackupStore.List())
        {
            var name = Path.GetFileName(dir);
            var size = Directory.Exists(dir) ? Directory.GetFiles(dir).Length : 0;
            _items.Add(new SnapshotItem
            {
                Name = name,
                Detail = $"{size} files",
                Kind = "snapshot",
            });
        }
        SnapshotList.ItemsSource = null;
        SnapshotList.ItemsSource = _items;
    }

    private void UpdateCurrent()
    {
        var page = _device.Page;
        if (page is null) return;
        var (light, speed, color) = page.CurrentLighting();
        CurrentDetail.Text = $"Effect: {page.Effect} · Brightness: {light} · Speed: {speed} · Sleep: {page.SleepHw}\n" +
                             $"Link: {_device.State.LinkKind} · Battery: {(_device.State.BatteryPercent >= 0 ? _device.State.BatteryPercent + "%" : "unknown")}";
    }

    private async void BackupButton_Click(object sender, RoutedEventArgs e)
    {
        var dir = await _device.BackupAsync();
        StatusBar.Message = dir is null ? "Backup is unavailable in demo mode." : $"Snapshot saved to {dir}";
        StatusBar.Severity = dir is null ? InfoBarSeverity.Warning : InfoBarSeverity.Success;
        StatusBar.IsOpen = true;
        RefreshList();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshList();

    private async void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _device.RefreshAsync(loadRgb: true, loadMatrix: true);
            var export = new
            {
                model = _device.Profile.Model,
                exportedAt = DateTimeOffset.Now,
                page = _device.Page?.Raw,
                rgb = _device.Rgb?.Select(c => c.ToHex()).ToArray(),
                matrices = _device.Matrices.ToDictionary(kv => kv.Key, kv => kv.Value),
            };
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "K681Studio", "exports");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"k681-state-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true }));
            StatusBar.Message = $"Exported to {path}";
            StatusBar.Severity = InfoBarSeverity.Success;
            StatusBar.IsOpen = true;
        }
        catch (Exception ex)
        {
            StatusBar.Message = ex.Message;
            StatusBar.Severity = InfoBarSeverity.Error;
            StatusBar.IsOpen = true;
        }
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

    public sealed class SnapshotItem
    {
        public string Name { get; set; } = "";
        public string Detail { get; set; } = "";
        public string Kind { get; set; } = "";
    }
}
