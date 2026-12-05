using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace K681Studio.App.Views;

public sealed partial class MacrosPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private readonly List<MacroDefinition> _macros = new();
    private int _selected = -1;
    private bool _loading;
    private bool _nameDirty;

    public MacrosPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Loc.LanguageChanged += (_, _) => ApplyLanguage();
        PopulateKeys();
        ApplyLanguage();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        _loading = true;
        StatusText.Text = "";
        try
        {
            var macros = await _device.ReadMacrosAsync();
            _macros.Clear();
            _macros.AddRange(macros);
            RefreshList();
            if (_macros.Count > 0) MacroList.SelectedIndex = 0;
            else ShowEditor(null);
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
            ShowEditor(null);
        }
        finally
        {
            _loading = false;
            UpdateWriteState();
        }
    }

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("macros.title");
        SubtitleText.Text = Loc.T("macros.subtitle");
        MacroListTitle.Text = Loc.IsArabic ? "الماكرو" : "Macros";
        EditorTitle.Text = Loc.IsArabic ? "محرر الماكرو" : "Macro editor";
        NoteText.Text = Loc.IsArabic
            ? "بعد الحفظ، اربط مفتاحاً بفتحة الماكرو هذه من صفحة تخطيط المفاتيح. مكتبة الماكرو محفوظة على لوحة المفاتيح."
            : "After saving, bind a key to this macro slot in Keymap. The macro library lives on the keyboard, so it follows you between PCs.";
        FlowDirection = Loc.FlowDirection;
    }

    private void UpdateWriteState()
    {
        bool wired = _device.IsDemo || _device.Device?.Link.Kind == "wired";
        WirelessBar.IsOpen = !wired && !_device.IsDemo;
        SaveButton.IsEnabled = wired && _selected >= 0;
        NewButton.IsEnabled = wired;
        DeleteButton.IsEnabled = wired && _selected >= 0;
        AddStepButton.IsEnabled = wired && _selected >= 0;
        RemoveStepButton.IsEnabled = wired && _selected >= 0;
    }

    private void PopulateKeys()
    {
        var options = new List<KeyOption>();
        foreach (int usage in HidTables.KeyboardUsages)
            options.Add(new KeyOption(HidTables.KeyName(usage), usage));
        KeyBox.ItemsSource = options;
        KeyBox.SelectedIndex = options.FindIndex(o => o.Value == 0x04);
    }

    private void RefreshList()
    {
        var rows = _macros.Select((m, i) => new MacroRow
        {
            Index = i,
            Name = string.IsNullOrWhiteSpace(m.Name) ? $"Macro {i + 1}" : m.Name,
            Summary = $"{m.Steps.Count} steps",
        }).ToList();
        MacroList.ItemsSource = null;
        MacroList.ItemsSource = rows;
    }

    private void ShowEditor(MacroDefinition? macro)
    {
        if (macro is null)
        {
            NameBox.Text = "";
            StepsList.ItemsSource = null;
            SlotHint.Text = "";
            return;
        }

        _loading = true;
        NameBox.Text = macro.Name;
        _loading = false;
        StepsList.ItemsSource = macro.Steps.Select((s, i) => new StepRow
        {
            Index = i,
            Description = $"{i + 1}. {s.KindName} {s.KeyName}" + (s.DelayMs > 0 ? $" +{s.DelayMs} ms" : ""),
        }).ToList();
        SlotHint.Text = Loc.IsArabic ? "المكتبة على الجهاز" : "Stored on keyboard";
    }

    private void MacroList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || MacroList.SelectedItem is not MacroRow row) return;
        _selected = row.Index;
        ShowEditor(_selected >= 0 && _selected < _macros.Count ? _macros[_selected] : null);
        UpdateWriteState();
    }

    private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _selected < 0 || _selected >= _macros.Count) return;
        _macros[_selected].Name = NameBox.Text;
        _nameDirty = true;
        RefreshList();
    }

    private void AddStepButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected < 0 || _selected >= _macros.Count) return;
        if (KeyBox.SelectedItem is not KeyOption key) return;
        double delay = double.IsNaN(DelayBox.Value) ? 0 : DelayBox.Value;
        _macros[_selected].Steps.Add(new MacroStep
        {
            Usage = key.Value,
            DelayMs = (int)Math.Clamp(delay, 0, 5000),
            Press = PressToggle.IsOn,
        });
        ShowEditor(_macros[_selected]);
        RefreshList();
        StatusText.Text = Loc.IsArabic ? "تمت إضافة الخطوة (لم تُحفظ بعد)." : "Step added (not saved yet).";
    }

    private void RemoveStepButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected < 0 || _selected >= _macros.Count) return;
        if (StepsList.SelectedItem is not StepRow row) return;
        if (row.Index >= 0 && row.Index < _macros[_selected].Steps.Count)
            _macros[_selected].Steps.RemoveAt(row.Index);
        ShowEditor(_macros[_selected]);
        RefreshList();
    }

    private void NewButton_Click(object sender, RoutedEventArgs e)
    {
        _macros.Add(new MacroDefinition { Name = $"Macro {_macros.Count + 1}" });
        RefreshList();
        MacroList.SelectedIndex = _macros.Count - 1;
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected < 0 || _selected >= _macros.Count) return;
        _macros.RemoveAt(_selected);
        _selected = -1;
        RefreshList();
        ShowEditor(null);
        await SaveAsync();
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected >= 0 && _selected < _macros.Count)
            _macros[_selected].Name = NameBox.Text;
        await SaveAsync();
    }

    private async Task SaveAsync()
    {
        SaveButton.IsEnabled = false;
        try
        {
            await _device.SaveMacrosAsync(_macros);
            StatusText.Text = Loc.IsArabic ? "تم الحفظ والتحقق من الجهاز." : "Saved and verified on the keyboard.";
            _nameDirty = false;
            RefreshList();
            UpdateWriteState();
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await ReloadAsync();

    public sealed class MacroRow
    {
        public int Index { get; set; }
        public string Name { get; set; } = "";
        public string Summary { get; set; } = "";
    }

    public sealed class StepRow
    {
        public int Index { get; set; }
        public string Description { get; set; } = "";
    }

    public sealed record KeyOption(string Label, int Value);
}
