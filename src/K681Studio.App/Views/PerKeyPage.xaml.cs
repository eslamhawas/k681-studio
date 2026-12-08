using K681Studio.App.Services;
using K681Studio.Core.Device;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Windows.UI;

namespace K681Studio.App.Views;

public sealed partial class PerKeyPage : Page
{
    private readonly DeviceService _device = DeviceService.Current;
    private RgbColor[] _colors = new RgbColor[126];
    private RgbColor _selectedColor = new(255, 0, 0);
    private readonly Stack<RgbColor[]> _undo = new();
    private readonly Stack<RgbColor[]> _redo = new();
    private bool _painting;
    private int _selectedKey = -1;
    private bool _loaded;

    public PerKeyPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        Loc.LanguageChanged += OnLanguageChanged;
        Keyboard.KeyPainted += Keyboard_KeyPainted;
        Keyboard.KeyClicked += Keyboard_KeyClicked;
        Keyboard.KnobClicked += (_, _) => { };
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _device.Changed += OnDeviceChanged;
        ApplyLanguage();
        try { await _device.RefreshAsync(loadRgb: true); } catch { }
        _colors = _device.Rgb?.ToArray() ?? new RgbColor[126];
        PushUndo();
        UpdateUi();
        _loaded = true;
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
        TitleText.Text = Loc.T("perkey.title");
        SubtitleText.Text = Loc.T("perkey.subtitle");
        ColorTitle.Text = Loc.T("common.color");
        ApplyButton.Content = Loc.T("perkey.apply");
        ClearButton.Content = Loc.T("perkey.clear");
        UndoButton.Content = Loc.IsArabic ? "تراجع" : "Undo";
        RedoButton.Content = Loc.IsArabic ? "إعادة" : "Redo";
        FlowDirection = Loc.FlowDirection;
    }

    private void UpdateUi()
    {
        if (!_loaded) return;
        if (!_device.SupportsWrites)
        {
            WirelessBar.IsOpen = true;
            ApplyButton.IsEnabled = _device.IsDemo;
        }
        else
        {
            WirelessBar.IsOpen = false;
            ApplyButton.IsEnabled = true;
        }

        Keyboard.SetColors(_colors, true);
        SelectedKeyText.Text = _selectedKey >= 0
            ? $"{_device.Profile.KeyByIndex(_selectedKey)?.Label ?? "Key"} · slot {_selectedKey}"
            : (Loc.IsArabic ? "لا يوجد مفتاح محدد" : "No key selected");
        StatusText.Text = _device.IsDemo
            ? (Loc.IsArabic ? "وضع العرض: لن تُكتب الألوان إلى الجهاز." : "Demo mode: colors stay local.")
            : _device.State.LinkKind == "bluetooth"
                ? (Loc.IsArabic ? "وضع البلوتوث: العرض فقط. وصّل USB للإرسال." : "Bluetooth mode: preview only. Connect USB to send.")
                : _device.State.LinkKind == "wireless"
                    ? (Loc.IsArabic ? "وضع 2.4G: العرض فقط. وصّل USB للإرسال." : "2.4G mode: preview only. Connect USB to send.")
                    : (Loc.IsArabic ? "جاهز للإرسال عبر USB." : "Ready to write over USB.");
    }

    private void Keyboard_KeyClicked(object? sender, KeyDef key)
    {
        _selectedKey = key.Index;
        Paint(key.Index);
    }

    private void Keyboard_KeyPainted(object? sender, int keyIndex)
    {
        if (!_painting)
        {
            _painting = true;
            PushUndo();
        }
        Paint(keyIndex);
    }

    private void Paint(int keyIndex)
    {
        if (keyIndex < 0 || keyIndex >= _colors.Length) return;
        _colors[keyIndex] = _selectedColor;
        Keyboard.SetColors(_colors, true);
        SelectedKeyText.Text = $"{_device.Profile.KeyByIndex(keyIndex)?.Label ?? "Key"} · slot {keyIndex}";
        Keyboard.PointerReleased += EndStroke;
    }

    private void EndStroke(object? sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        _painting = false;
        Keyboard.PointerReleased -= EndStroke;
    }

    private void Swatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || !int.TryParse(button.Tag?.ToString(), out int index)) return;
        _selectedColor = index switch
        {
            0 => new RgbColor(255, 59, 48),
            1 => new RgbColor(52, 199, 89),
            2 => new RgbColor(10, 132, 255),
            3 => new RgbColor(255, 214, 10),
            4 => new RgbColor(255, 45, 146),
            5 => new RgbColor(50, 213, 245),
            6 => new RgbColor(242, 245, 250),
            _ => new RgbColor(0, 0, 0),
        };
        Picker.Color = Color.FromArgb(255, _selectedColor.R, _selectedColor.G, _selectedColor.B);
    }

    private void Picker_ColorChanged(ColorPicker sender, ColorChangedEventArgs args)
    {
        _selectedColor = new RgbColor(args.NewColor.R, args.NewColor.G, args.NewColor.B);
    }

    private void PushUndo()
    {
        _undo.Push(_colors.ToArray());
        _redo.Clear();
        if (_undo.Count > 40)
        {
            var keep = _undo.Take(40).Reverse().ToArray();
            _undo.Clear();
            foreach (var item in keep) _undo.Push(item);
        }
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        if (_undo.Count == 0) return;
        _redo.Push(_colors.ToArray());
        _colors = _undo.Pop();
        Keyboard.SetColors(_colors, true);
    }

    private void RedoButton_Click(object sender, RoutedEventArgs e)
    {
        if (_redo.Count == 0) return;
        _undo.Push(_colors.ToArray());
        _colors = _redo.Pop();
        Keyboard.SetColors(_colors, true);
    }

    private async void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyButton.IsEnabled = false;
        try
        {
            await _device.WriteRgbAsync(_colors);
            StatusText.Text = Loc.IsArabic ? "تم إرسال الألوان." : "Colors sent to the keyboard.";
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
        finally
        {
            ApplyButton.IsEnabled = true;
        }
    }

    private async void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        PushUndo();
        _colors = new RgbColor[126];
        Keyboard.SetColors(_colors, true);
        try
        {
            await _device.WriteRgbAsync(_colors);
        }
        catch (Exception ex)
        {
            ErrorBar.Message = ex.Message;
            ErrorBar.IsOpen = true;
        }
    }
}
