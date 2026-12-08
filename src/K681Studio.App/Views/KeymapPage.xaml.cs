using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace K681Studio.App.Views;

public sealed partial class KeymapPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private int _layer;
    private int _selectedKey = -1;

    private sealed record Option(string Label, int Value, string Kind);

    public KeymapPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Loc.LanguageChanged += OnLanguageChanged;
        Keyboard.KeyClicked += Keyboard_KeyClicked;
        PopulateCategories();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _device.Changed += OnDeviceChanged;
        ApplyLanguage();
        try { await _device.RefreshAsync(loadMatrix: true); } catch { }
        UpdateUi();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _device.Changed -= OnDeviceChanged;
        Loc.LanguageChanged -= OnLanguageChanged;
    }

    private void OnDeviceChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(UpdateUi);
    private void OnLanguageChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(ApplyLanguage);

    private void ApplyLanguage()
    {
        TitleText.Text = Loc.T("keymap.title");
        SubtitleText.Text = Loc.T("keymap.subtitle");
        LayerLabel.Text = Loc.T("keymap.layer");
        SelectedTitle.Text = Loc.T("keymap.selectkey");
        AssignTitle.Text = Loc.T("keymap.assign");
        AssignButton.Content = Loc.T("keymap.assign");
        ClearButton.Content = Loc.IsArabic ? "مسح المفتاح" : "Clear key";
        FlowDirection = Loc.FlowDirection;
    }

    private void PopulateCategories()
    {
        CategoryBox.Items.Clear();
        CategoryBox.Items.Add(new Option(Loc.IsArabic ? "مفتاح لوحة مفاتيح" : "Keyboard key", 0, "key"));
        CategoryBox.Items.Add(new Option(Loc.IsArabic ? "وسائط" : "Media / system", 1, "media"));
        CategoryBox.Items.Add(new Option(Loc.IsArabic ? "أمر" : "Command", 2, "command"));
        CategoryBox.Items.Add(new Option(Loc.IsArabic ? "وظيفة داخلية" : "Keyboard built-in", 3, "builtin"));
        CategoryBox.Items.Add(new Option(Loc.IsArabic ? "زر ماوس" : "Mouse button", 4, "mouse"));
        CategoryBox.Items.Add(new Option(Loc.IsArabic ? "ماكرو" : "Macro", 5, "macro"));
        CategoryBox.Items.Add(new Option(Loc.IsArabic ? "مسح" : "Empty", 6, "empty"));
        CategoryBox.SelectedIndex = 0;
    }

    private void UpdateUi()
    {
        bool wired = _device.SupportsWrites || _device.IsDemo;
        WirelessBar.IsOpen = !wired;
        AssignButton.IsEnabled = wired && _selectedKey >= 0;
        ClearButton.IsEnabled = wired && _selectedKey >= 0;

        if (_layer > 0 && (_device.State.LinkKind == "wireless" || _device.State.LinkKind == "bluetooth") && !_device.IsDemo)
            WirelessBar.IsOpen = true;

        UpdateKeyboard();
        UpdateSelectedPanel();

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

    private void UpdateKeyboard()
    {
        if (!_device.Matrices.TryGetValue(_layer, out var matrix))
        {
            Keyboard.SetColors(null, false);
            Keyboard.SetBindings(null);
            return;
        }

        var labels = new Dictionary<int, string>();
        foreach (var key in _device.Profile.VisibleKeys)
        {
            int off = key.Index * 4;
            if (off + 4 > matrix.Length) continue;
            var binding = KeyBinding.Decode(matrix.AsSpan(off, 4));
            if (binding.Kind == BindingKind.Empty) continue;
            if (binding.Kind == BindingKind.Key && key.Action.Length >= 2 && binding.Usage == key.Action[1])
                continue;
            labels[key.Index] = binding.DisplayName;
        }
        Keyboard.SetColors(null, false);
        Keyboard.SetBindings(labels);
        if (_selectedKey >= 0)
            Keyboard.SetSelected(_selectedKey);
    }

    private void UpdateSelectedPanel()
    {
        if (_selectedKey < 0)
        {
            SelectedKeyName.Text = "—";
            CurrentBindingText.Text = "Current: —";
            return;
        }

        var key = _device.Profile.KeyByIndex(_selectedKey);
        SelectedKeyName.Text = key?.Label ?? $"Slot {_selectedKey}";
        if (_device.Matrices.TryGetValue(_layer, out var matrix) && _selectedKey * 4 + 4 <= matrix.Length)
        {
            var binding = KeyBinding.Decode(matrix.AsSpan(_selectedKey * 4, 4));
            CurrentBindingText.Text = (Loc.IsArabic ? "الحالي: " : "Current: ") + binding.DisplayName;
        }
        else
        {
            CurrentBindingText.Text = "Current: —";
        }
    }

    private void Keyboard_KeyClicked(object? sender, KeyDef key)
    {
        _selectedKey = key.Index;
        UpdateSelectedPanel();
        UpdateUi();
    }

    private void LayerBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LayerBox.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int layer))
        {
            _layer = layer;
            UpdateKeyboard();
            UpdateSelectedPanel();
        }
    }

    private void CategoryBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryBox.SelectedItem is not Option category) return;
        ActionBox.Items.Clear();
        switch (category.Kind)
        {
            case "key":
                foreach (int usage in HidTables.KeyboardUsages)
                    ActionBox.Items.Add(new Option(HidTables.KeyName(usage), usage, "key"));
                break;
            case "media":
                foreach (int usage in HidTables.ConsumerUsages)
                    ActionBox.Items.Add(new Option(HidTables.ConsumerName(usage), usage, "media"));
                break;
            case "command":
                foreach (int cmd in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 12, 13 })
                    ActionBox.Items.Add(new Option(HidTables.CommandName(cmd), cmd, "command"));
                break;
            case "builtin":
                foreach (var (code, label) in new (int, string)[]
                {
                    (0x01, "Lock Win"), (0x08, "2.4G Channel"), (0x0A, "Game Mode"),
                    (0x0C, "Show Battery"), (0x18, "Windows Mode"), (0x19, "Android Mode"),
                    (0x1A, "macOS Mode"), (0x1B, "Linux Mode"), (0x1D, "Knob / Mode Key"),
                })
                    ActionBox.Items.Add(new Option(label, code, "builtin"));
                break;
            case "mouse":
                ActionBox.Items.Add(new Option("Left", 1, "mouse"));
                ActionBox.Items.Add(new Option("Right", 2, "mouse"));
                ActionBox.Items.Add(new Option("Middle", 4, "mouse"));
                break;
            case "macro":
                for (int i = 1; i <= 34; i++)
                    ActionBox.Items.Add(new Option($"Macro {i}", i, "macro"));
                break;
            case "empty":
                ActionBox.Items.Add(new Option("Empty", 0, "empty"));
                break;
        }
        if (ActionBox.Items.Count > 0) ActionBox.SelectedIndex = 0;
    }

    private async void AssignButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedKey < 0 || ActionBox.SelectedItem is not Option option) return;
        var binding = option.Kind switch
        {
            "key" => new KeyBinding(BindingKind.Key, Usage: option.Value),
            "media" => new KeyBinding(BindingKind.Consumer, Usage: option.Value),
            "command" => new KeyBinding(BindingKind.Command, Command: option.Value),
            "builtin" => new KeyBinding(BindingKind.Builtin, Group: 7, Raw3: (byte)option.Value),
            "mouse" => new KeyBinding(BindingKind.Mouse, MouseMask: option.Value),
            "macro" => new KeyBinding(BindingKind.Macro, MacroSlot: option.Value),
            _ => KeyBinding.Empty,
        };

        AssignButton.IsEnabled = false;
        try
        {
            await _device.SetKeyAsync(_layer, _selectedKey, binding);
            UpdateKeyboard();
            UpdateSelectedPanel();
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            AssignButton.IsEnabled = true;
        }
    }

    private async void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedKey < 0) return;
        ClearButton.IsEnabled = false;
        try
        {
            await _device.SetKeyAsync(_layer, _selectedKey, KeyBinding.Empty);
            UpdateKeyboard();
            UpdateSelectedPanel();
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            ClearButton.IsEnabled = true;
        }
    }
}
