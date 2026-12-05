using K681Studio.Core.Device;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;

namespace K681Studio.App.Controls;

public sealed partial class KeyboardView : UserControl
{
    public K681Profile Profile { get; } = K681Profile.Load();

    public event EventHandler<KeyDef>? KeyClicked;
    public event EventHandler<int>? KeyPainted;
    public event EventHandler? KnobClicked;

    private readonly Dictionary<int, Border> _keyBorders = new();
    private readonly Dictionary<int, TextBlock> _keyLabels = new();
    private readonly Dictionary<int, TextBlock> _secondaryLabels = new();
    private RgbColor[]? _colors;
    private Dictionary<int, string>? _bindings;
    private bool _showColors;
    private bool _dragging;
    private int _selectedIndex = -1;

    public KeyboardView()
    {
        InitializeComponent();
        Build();
        ActualThemeChanged += (_, _) => ApplyKeyBrushes();
        Knob.PointerPressed += (_, _) =>
        {
            SetSelected(90);
            KnobClicked?.Invoke(this, EventArgs.Empty);
        };
        Knob.PointerEntered += (_, _) => Knob.BorderBrush = AccentBrush();
        Knob.PointerExited += (_, _) => Knob.BorderBrush = KeyBorderBrush();
        PointerReleased += (_, _) => _dragging = false;
    }

    public void SetColors(RgbColor[]? colors, bool showColors = true)
    {
        _colors = colors;
        _showColors = showColors;
        ApplyKeyBrushes();
    }

    public void SetBindings(Dictionary<int, string>? bindings)
    {
        _bindings = bindings;
        ApplyBindings();
    }

    public void SetSelected(int keyIndex)
    {
        _selectedIndex = keyIndex;
        foreach (var (index, border) in _keyBorders)
        {
            border.BorderBrush = index == _selectedIndex ? AccentBrush() : KeyBorderBrush();
            border.BorderThickness = index == _selectedIndex ? new Thickness(2) : new Thickness(1);
        }
    }

    public void SetHint(string? text)
    {
        HintText.Text = text ?? "";
        HintText.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Build()
    {
        foreach (var key in Profile.VisibleKeys.OrderBy(k => k.Index))
        {
            var border = new Border
            {
                Width = key.W,
                Height = key.H,
                CornerRadius = new CornerRadius(key.H >= 40 ? 7 : 5),
                BorderThickness = new Thickness(1),
                Background = KeyBrush(),
                BorderBrush = KeyBorderBrush(),
            };
            Canvas.SetLeft(border, key.X);
            Canvas.SetTop(border, key.Y);

            var grid = new Grid();
            var main = new TextBlock
            {
                Text = ShortLabel(key.Label),
                FontSize = key.W >= 50 ? 10.5 : key.W >= 35 ? 9.5 : 8,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = Math.Max(10, key.W - 4),
                MaxHeight = Math.Max(10, key.H - 4),
                Foreground = KeyTextBrush(),
            };
            var secondary = new TextBlock
            {
                FontSize = 7,
                Opacity = 0.65,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 3),
                Foreground = KeyTextBrush(),
                Visibility = Visibility.Collapsed,
            };
            grid.Children.Add(main);
            grid.Children.Add(secondary);
            border.Child = grid;

            border.Tag = key;
            border.PointerPressed += (_, e) =>
            {
                _dragging = true;
                SetSelected(key.Index);
                KeyClicked?.Invoke(this, key);
                KeyPainted?.Invoke(this, key.Index);
                e.Handled = true;
            };
            border.PointerEntered += (_, _) =>
            {
                if (_dragging) KeyPainted?.Invoke(this, key.Index);
                else if (key.Index != _selectedIndex)
                    border.BorderBrush = AccentBrush();
            };
            border.PointerExited += (_, _) =>
            {
                if (key.Index != _selectedIndex)
                    border.BorderBrush = KeyBorderBrush();
            };
            ToolTipService.SetToolTip(border, $"{key.Label}\nMatrix slot {key.Index}");

            _keyBorders[key.Index] = border;
            _keyLabels[key.Index] = main;
            _secondaryLabels[key.Index] = secondary;
            KeysCanvas.Children.Add(border);
        }
        ApplyKeyBrushes();
    }

    private void ApplyKeyBrushes()
    {
        var accent = AccentBrush();
        var border = KeyBorderBrush();
        foreach (var (index, keyBorder) in _keyBorders)
        {
            var color = _showColors && _colors is not null && index < _colors.Length
                ? _colors[index]
                : (RgbColor?)null;

            if (color is { } c && (c.R != 0 || c.G != 0 || c.B != 0))
            {
                keyBorder.Background = new SolidColorBrush(Color.FromArgb(255, c.R, c.G, c.B));
                int luma = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
                var fg = luma > 150 ? Colors.Black : Colors.White;
                _keyLabels[index].Foreground = new SolidColorBrush(fg);
                _secondaryLabels[index].Foreground = new SolidColorBrush(fg);
            }
            else
            {
                keyBorder.Background = KeyBrush();
                _keyLabels[index].Foreground = KeyTextBrush();
                _secondaryLabels[index].Foreground = KeyTextBrush();
            }

            keyBorder.BorderBrush = index == _selectedIndex ? accent : border;
            keyBorder.BorderThickness = index == _selectedIndex ? new Thickness(2) : new Thickness(1);
        }
    }

    private void ApplyBindings()
    {
        foreach (var (index, label) in _secondaryLabels)
        {
            if (_bindings is not null && _bindings.TryGetValue(index, out var text) && !string.IsNullOrWhiteSpace(text))
            {
                label.Text = text;
                label.Visibility = Visibility.Visible;
                var key = Profile.KeyByIndex(index);
                if (key is not null)
                    ToolTipService.SetToolTip(_keyBorders[index], $"{key.Label}\n{text}\nMatrix slot {index}");
            }
            else
            {
                label.Visibility = Visibility.Collapsed;
            }
        }
    }

    private static string ShortLabel(string label) => label switch
    {
        "Backspace" => "Bksp",
        "CapsLock" => "Caps",
        "Insert" => "Ins",
        "Delete" => "Del",
        "PageUp" or "PgUp" => "PgUp",
        "PageDown" or "PgDn" => "PgDn",
        "LShift" or "RShift" => "Shift",
        "LCtrl" or "RCtrl" => "Ctrl",
        "LWin" or "RWin" => "Win",
        "LAlt" or "RAlt" => "Alt",
        "Left" => "←",
        "Right" => "→",
        "Down" => "↓",
        "Up" => "↑",
        _ => label,
    };

    private static SolidColorBrush KeyBrush() =>
        (SolidColorBrush)Application.Current.Resources["AppKeyBrush"];

    private static SolidColorBrush KeyTextBrush() =>
        (SolidColorBrush)Application.Current.Resources["AppKeyTextBrush"];

    private static SolidColorBrush KeyBorderBrush() =>
        (SolidColorBrush)Application.Current.Resources["AppKeyBorderBrush"];

    private static SolidColorBrush AccentBrush() =>
        (SolidColorBrush)Application.Current.Resources["AppAccentBrush"];
}
