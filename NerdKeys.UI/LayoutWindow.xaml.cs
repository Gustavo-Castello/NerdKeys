using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using NerdKeys.Core;
using Brush = System.Windows.Media.Brush;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;

namespace NerdKeys.UI;

/// <summary>
/// Tela "Layout do teclado": lista os layouts para usar no Magic Keyboard e mostra,
/// num desenho do teclado, o que cada tecla digita (normal, com Shift e com ⌥ direito).
/// </summary>
public partial class LayoutWindow : Window
{
    private readonly Dictionary<string, Dictionary<ushort, KeyboardLayoutSwitcher.KeyFace>> _cache = new();

    /// <summary>Valor escolhido para a opção (auto, off ou tip), quando a pessoa confirma.</summary>
    public string? Chosen { get; private set; }

    private readonly string _current;
    private readonly List<(LayoutCatalog.Entry entry, ListBoxItem item, TextBlock check)> _rows = new();

    public LayoutWindow(string current)
    {
        InitializeComponent();
        Theme.Attach(this);
        _current = string.IsNullOrWhiteSpace(current) ? KeyboardLayoutSwitcher.Auto : current;

        foreach (var e in LayoutCatalog.Available())
        {
            var check = new TextBlock
            {
                Text = "\uE73E", FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                FontSize = 14, Foreground = (Brush)FindResource("Accent"), VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Hidden, Margin = new Thickness(8, 0, 0, 0),
            };
            var item = new ListBoxItem { Tag = e, Content = BuildItem(e, check) };
            item.MouseDoubleClick += (_, _) => Use_Click(this, new RoutedEventArgs());
            _rows.Add((e, item, check));
        }
        Rebuild("");

        var selected = _rows.FirstOrDefault(r => IsCurrent(r.entry)).item ?? _rows[0].item;
        LayoutList.SelectedItem = selected;
        Loaded += (_, _) => { LayoutList.ScrollIntoView(selected); selected.Focus(); };
    }

    /// <summary>true para a opção gravada hoje (mostra o selo "Em uso").</summary>
    private bool IsCurrent(LayoutCatalog.Entry e)
    {
        if (_current is KeyboardLayoutSwitcher.Auto or KeyboardLayoutSwitcher.Off) return _current == e.Setting;
        if (e.Setting is KeyboardLayoutSwitcher.Auto or KeyboardLayoutSwitcher.Off) return false;
        return string.Equals(e.Klid, LayoutCatalog.KlidOf(_current), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Monta a lista com seções, filtrando pela busca (nome, descrição ou sigla).</summary>
    private void Rebuild(string query)
    {
        var keep = LayoutList.SelectedItem;
        LayoutList.Items.Clear();
        string q = query.Trim();
        string? lastGroup = null;
        int shown = 0;
        foreach (var (e, item, _) in _rows)
        {
            if (q.Length > 0 && !Matches(e, q)) continue;
            if (e.Group != lastGroup)
            {
                lastGroup = e.Group;
                LayoutList.Items.Add(new ListBoxItem
                {
                    IsEnabled = false, Focusable = false, IsHitTestVisible = false,
                    Content = new TextBlock
                    {
                        Text = Loc.T(e.Group), FontSize = 11, FontWeight = FontWeights.SemiBold,
                        Foreground = (Brush)FindResource("TextSecondary"), Margin = new Thickness(0, shown == 0 ? 0 : 6, 0, 0),
                    },
                });
            }
            LayoutList.Items.Add(item);
            shown++;
        }
        NoResults.Visibility = shown == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (keep != null && LayoutList.Items.Contains(keep)) LayoutList.SelectedItem = keep;
    }

    private static bool Matches(LayoutCatalog.Entry e, string q) =>
        Contains(Title(e), q) || Contains(Description(e), q) || Contains(e.Badge, q) || Contains(Loc.T(e.Group), q);

    private static bool Contains(string text, string q) =>
        System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(text, q,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Rebuild(SearchBox.Text);
    }

    private static string Title(LayoutCatalog.Entry e) => e.Setting switch
    {
        KeyboardLayoutSwitcher.Auto => Loc.T("layoutwin.auto"),
        KeyboardLayoutSwitcher.Off => Loc.T("layout.off"),
        _ => KeyboardLayoutSwitcher.LayoutName(e.Klid).Replace(" (NerdKeys)", ""),
    };

    private static string Description(LayoutCatalog.Entry e) =>
        e.DescriptionKey == null ? "" : Loc.T(e.DescriptionKey);

    /// <summary>Item: selo com a sigla, nome, descrição curta, "Em uso" e ✓ quando escolhido.</summary>
    private UIElement BuildItem(LayoutCatalog.Entry e, TextBlock check)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        bool off = e.Setting == KeyboardLayoutSwitcher.Off;
        var badge = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Top,
            Background = (Brush)FindResource(e.Recommended ? "Accent" : "Subtle"),
            BorderBrush = (Brush)FindResource("CardBorder"), BorderThickness = new Thickness(e.Recommended ? 0 : 1),
            Child = new TextBlock
            {
                Text = e.Recommended ? "\uE765" : off ? "\uE711" : e.Badge,
                FontFamily = e.Recommended || off
                    ? new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets")
                    : new System.Windows.Media.FontFamily("Segoe UI Variable Display, Segoe UI"),
                FontSize = e.Recommended || off ? 15 : 12, FontWeight = FontWeights.SemiBold,
                Foreground = e.Recommended ? System.Windows.Media.Brushes.White : (Brush)FindResource("TextSecondary"),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        };
        grid.Children.Add(badge);

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var head = new WrapPanel();
        head.Children.Add(new TextBlock { Text = Title(e), FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, MaxWidth = 190 });
        if (IsCurrentEntry(e))
            head.Children.Add(Chip(Loc.T("layoutwin.inUse")));
        text.Children.Add(head);
        string desc = Description(e);
        if (desc.Length > 0)
            text.Children.Add(new TextBlock
            {
                Text = desc, FontSize = 12, TextWrapping = TextWrapping.Wrap,
                Foreground = (Brush)FindResource("TextSecondary"), Margin = new Thickness(0, 2, 0, 0),
            });
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);

        Grid.SetColumn(check, 2);
        grid.Children.Add(check);
        return grid;
    }

    // IsCurrent depende de _current, que já está definido quando os itens são montados.
    private bool IsCurrentEntry(LayoutCatalog.Entry e) => IsCurrent(e);

    private Border Chip(string text) => new()
    {
        Background = (Brush)FindResource("AccentSoft"), CornerRadius = new CornerRadius(8),
        Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(6, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock { Text = text, FontSize = 11, Foreground = (Brush)FindResource("AccentText") },
    };

    private void LayoutList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LayoutList.SelectedItem is not ListBoxItem { Tag: LayoutCatalog.Entry entry }) return;
        foreach (var r in _rows) r.check.Visibility = r.entry == entry ? Visibility.Visible : Visibility.Hidden;
        PreviewTitle.Text = entry.Setting == KeyboardLayoutSwitcher.Auto
            ? SafeDescribe(KeyboardLayoutSwitcher.AutoTip())
            : Title(entry);
        PreviewSub.Text = Description(entry);
        DrawKeyboard(entry.Klid);
    }

    private static string SafeDescribe(string tip)
    {
        try { return KeyboardLayoutSwitcher.DescribeTip(tip); } catch { return tip; }
    }

    // ---------------------------------------------------------------- desenho do teclado
    // Medidas em "unidades" de tecla (1u = 40 px + 4 px de vão), nas proporções do
    // Magic Keyboard: todas as fileiras somam 14,5u.
    private const double Unit = 44, Gap = 4, KeyH = 40, FnRowH = 22;

    private static readonly Brush KeyText = Frozen(0x2B, 0x2B, 0x2E);
    private static readonly Brush KeySubText = Frozen(0x86, 0x86, 0x8B);
    private static readonly Brush DeadText = Frozen(0xE0, 0x7A, 0x10);
    private static readonly Brush KeyEdge = Frozen(0xC6, 0xC7, 0xCC);
    private static readonly Brush KeyFace = MakeKeyFace();

    private static SolidColorBrush Frozen(byte r, byte g, byte b)
    {
        var br = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        br.Freeze();
        return br;
    }

    private static Brush MakeKeyFace()
    {
        var br = new LinearGradientBrush(System.Windows.Media.Color.FromRgb(0xFF, 0xFF, 0xFF),
            System.Windows.Media.Color.FromRgb(0xF4, 0xF4, 0xF6), 90);
        br.Freeze();
        return br;
    }

    private void DrawKeyboard(string klid)
    {
        KeyboardPanel.Children.Clear();
        KeyboardPanel.Opacity = klid.Length == 0 ? 0.45 : 1;

        Dictionary<ushort, KeyboardLayoutSwitcher.KeyFace> faces = new();
        if (klid.Length > 0 && !_cache.TryGetValue(klid, out faces!))
        {
            try { faces = KeyboardLayoutSwitcher.Preview(klid, LayoutCatalog.Rows.SelectMany(r => r)); }
            catch { faces = new(); }
            _cache[klid] = faces;
        }
        faces ??= new();

        // Fileira de funções (meia altura): esc, F1–F12 com os ícones do Mac e o Touch ID.
        var fnRow = Row(FnRowH);
        fnRow.Children.Add(Key(1.5, FnRowH, Word("esc", HorizontalAlignment.Left)));
        string[] icons = { "\uEC8A", "\uE706", "\uE7C4", "\uE721", "\uE720", "\uE708", "\uE892", "\uE768", "\uE893", "\uE74F", "\uE993", "\uE995" };
        foreach (var g in icons) fnRow.Children.Add(Key(1, FnRowH, Icon(System.Text.RegularExpressions.Regex.Unescape(g))));
        fnRow.Children.Add(Key(1, FnRowH, new Ellipse
        {
            Width = 14, Height = 14, Stroke = KeyEdge, StrokeThickness = 1.2,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        }));
        KeyboardPanel.Children.Add(fnRow);

        // Fileiras de caracteres, com as teclas especiais nas larguras do teclado real.
        (string label, double w, HorizontalAlignment a)[] left =
            { ("", 0, HorizontalAlignment.Left), ("tab", 1.5, HorizontalAlignment.Left), ("caps lock", 1.75, HorizontalAlignment.Left), ("shift", 2.25, HorizontalAlignment.Left) };
        (string label, double w, HorizontalAlignment a)[] right =
            { ("delete", 1.5, HorizontalAlignment.Right), ("", 0, HorizontalAlignment.Right), ("return", 1.75, HorizontalAlignment.Right), ("shift", 2.25, HorizontalAlignment.Right) };
        for (int r = 0; r < LayoutCatalog.Rows.Length; r++)
        {
            var row = Row(KeyH);
            if (left[r].w > 0) row.Children.Add(Key(left[r].w, KeyH, Word(left[r].label, left[r].a)));
            foreach (var sc in LayoutCatalog.Rows[r])
                row.Children.Add(CharKey(faces.TryGetValue(sc, out var f) ? f : default));
            if (right[r].w > 0) row.Children.Add(Key(right[r].w, KeyH, Word(right[r].label, right[r].a)));
            KeyboardPanel.Children.Add(row);
        }

        // Última fileira: fn/globo, control, option, command, espaço, command, option e setas em T.
        var bottom = Row(KeyH);
        bottom.Children.Add(Key(1, KeyH, Modifier("fn", "\uE774", true)));
        bottom.Children.Add(Key(1, KeyH, Modifier("control", "⌃")));
        bottom.Children.Add(Key(1, KeyH, Modifier("option", "⌥")));
        bottom.Children.Add(Key(1.25, KeyH, Modifier("command", "⌘")));
        bottom.Children.Add(Key(5, KeyH, new Grid()));
        bottom.Children.Add(Key(1.25, KeyH, Modifier("command", "⌘", right: true)));
        bottom.Children.Add(Key(1, KeyH, Modifier("option", "⌥", right: true)));
        bottom.Children.Add(ArrowKey("◀", KeyH * 0.5, VerticalAlignment.Bottom));
        var upDown = new StackPanel { Width = Unit - Gap, Margin = new Thickness(0, 0, Gap, 0) };
        upDown.Children.Add(ArrowShell("▲", new Thickness(0, 0, 0, 2)));
        upDown.Children.Add(ArrowShell("▼", new Thickness(0)));
        bottom.Children.Add(upDown);
        bottom.Children.Add(ArrowKey("▶", KeyH * 0.5, VerticalAlignment.Bottom, last: true));
        KeyboardPanel.Children.Add(bottom);
    }

    private static StackPanel Row(double height) => new()
    {
        Orientation = Orientation.Horizontal, Height = height, Margin = new Thickness(0, 0, 0, Gap),
    };

    /// <summary>Tecla branca com borda mais escura embaixo (dá o relevo da tecla).</summary>
    private static Border Key(double units, double height, UIElement child, bool last = false) => new()
    {
        Width = units * Unit - Gap, Height = height, Margin = new Thickness(0, 0, last ? 0 : Gap, 0),
        CornerRadius = new CornerRadius(5),
        Background = KeyFace, BorderBrush = KeyEdge, BorderThickness = new Thickness(0.8, 0.8, 0.8, 1.8),
        Child = child, SnapsToDevicePixels = true,
    };

    private static Border ArrowKey(string glyph, double height, VerticalAlignment v, bool last = false)
    {
        var b = Key(1, height, ArrowText(glyph), last);
        b.VerticalAlignment = v;
        return b;
    }

    private static Border ArrowShell(string glyph, Thickness margin)
    {
        var b = Key(1, (KeyH - 2) / 2, ArrowText(glyph), last: true);
        b.Margin = margin;
        return b;
    }

    private static TextBlock ArrowText(string glyph) => new()
    {
        Text = glyph, FontSize = 7, Foreground = KeySubText,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
    };

    private static TextBlock Word(string text, HorizontalAlignment align) => new()
    {
        Text = text, FontSize = 9.5, Foreground = KeySubText,
        HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 6, 4),
    };

    private static TextBlock Icon(string glyph) => new()
    {
        Text = glyph, FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        FontSize = 10, Foreground = KeySubText,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Tecla modificadora: símbolo em cima, nome embaixo (como no Magic Keyboard).</summary>
    private static Grid Modifier(string word, string symbol, bool iconFont = false, bool right = false)
    {
        var g = new Grid();
        var sym = new TextBlock
        {
            Text = iconFont ? System.Text.RegularExpressions.Regex.Unescape(symbol) : symbol,
            FontSize = iconFont ? 10 : 11, Foreground = KeySubText,
            HorizontalAlignment = right ? HorizontalAlignment.Left : HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(5, 3, 5, 0),
        };
        if (iconFont) sym.FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        g.Children.Add(sym);
        g.Children.Add(Word(word, right ? HorizontalAlignment.Right : HorizontalAlignment.Left));
        return g;
    }

    private Border CharKey(KeyboardLayoutSwitcher.KeyFace f)
    {
        var grid = new Grid();
        string normal = f.Normal ?? "", shift = f.Shift ?? "";
        // Letra: mostra só a maiúscula, centralizada, como no teclado de verdade.
        if (normal.Length == 1 && char.IsLetter(normal[0]) && shift == normal.ToUpperInvariant())
        {
            grid.Children.Add(Label(shift, HorizontalAlignment.Center, VerticalAlignment.Center, 14));
        }
        else
        {
            grid.Children.Add(Label(shift, HorizontalAlignment.Center, VerticalAlignment.Top, 11.5));
            grid.Children.Add(Label(normal, HorizontalAlignment.Center, VerticalAlignment.Bottom, 12.5));
        }
        grid.Children.Add(Label(f.AltGr, HorizontalAlignment.Right, VerticalAlignment.Bottom, 9, secondary: true, corner: true));
        return Key(1, KeyH, grid);
    }

    private static TextBlock Label(string? text, HorizontalAlignment h, VerticalAlignment v, double size,
        bool secondary = false, bool corner = false)
    {
        text ??= "";
        bool dead = text.EndsWith('*');
        if (dead) text = text[..^1];
        return new TextBlock
        {
            Text = text, FontSize = size, HorizontalAlignment = h, VerticalAlignment = v,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Variable Display, Segoe UI"),
            Margin = corner ? new Thickness(0, 0, 4, 2) : new Thickness(2, 1, 2, 2),
            FontWeight = dead ? FontWeights.Bold : FontWeights.Normal,
            Foreground = dead ? DeadText : secondary ? KeySubText : KeyText,
        };
    }

    private void Use_Click(object sender, RoutedEventArgs e)
    {
        if (LayoutList.SelectedItem is ListBoxItem { Tag: LayoutCatalog.Entry entry })
        {
            try { Chosen = LayoutCatalog.SettingFor(entry); } catch { Chosen = entry.Setting; }
        }
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
