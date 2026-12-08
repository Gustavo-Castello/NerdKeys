using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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

    public LayoutWindow(string current)
    {
        InitializeComponent();
        Theme.Attach(this);

        string currentKlid = LayoutCatalog.KlidOf(current);
        foreach (var e in LayoutCatalog.Entries)
        {
            var item = new ListBoxItem { Tag = e, Content = BuildItem(e), Padding = new Thickness(10, 8, 10, 8) };
            LayoutList.Items.Add(item);
            bool match = current == e.Setting
                || (current != KeyboardLayoutSwitcher.Auto && current != KeyboardLayoutSwitcher.Off
                    && e.Setting != KeyboardLayoutSwitcher.Auto && e.Setting != KeyboardLayoutSwitcher.Off
                    && string.Equals(e.Klid, currentKlid, StringComparison.OrdinalIgnoreCase));
            if (match && LayoutList.SelectedItem == null) LayoutList.SelectedItem = item;
        }
        if (LayoutList.SelectedItem == null) LayoutList.SelectedIndex = 0;
        LayoutList.ScrollIntoView(LayoutList.SelectedItem);
    }

    private static string Title(LayoutCatalog.Entry e) => e.Setting switch
    {
        KeyboardLayoutSwitcher.Auto => Loc.T("layoutwin.auto"),
        KeyboardLayoutSwitcher.Off => Loc.T("layout.off"),
        _ => KeyboardLayoutSwitcher.LayoutName(e.Klid),
    };

    private static string Description(LayoutCatalog.Entry e) =>
        e.DescriptionKey == null ? "" : Loc.T(e.DescriptionKey);

    private UIElement BuildItem(LayoutCatalog.Entry e)
    {
        var panel = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(new TextBlock { Text = Title(e), FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, MaxWidth = 200 });
        if (e.Recommended)
        {
            var chip = new Border
            {
                Background = (Brush)FindResource("AccentSoft"), CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = Loc.T("layoutwin.recommended"), FontSize = 11, Foreground = (Brush)FindResource("AccentText") },
            };
            head.Children.Add(chip);
        }
        panel.Children.Add(head);
        string desc = Description(e);
        if (desc.Length > 0)
            panel.Children.Add(new TextBlock
            {
                Text = desc, FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxWidth = 250,
                Foreground = (Brush)FindResource("TextSecondary"), Margin = new Thickness(0, 2, 0, 0),
            });
        return panel;
    }

    private void LayoutList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LayoutList.SelectedItem is not ListBoxItem { Tag: LayoutCatalog.Entry entry }) return;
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

    private void DrawKeyboard(string klid)
    {
        KeyboardPanel.Children.Clear();
        KeyboardPanel.Opacity = klid.Length == 0 ? 0.35 : 1;

        Dictionary<ushort, KeyboardLayoutSwitcher.KeyFace> faces = new();
        if (klid.Length > 0 && !_cache.TryGetValue(klid, out faces!))
        {
            try { faces = KeyboardLayoutSwitcher.Preview(klid, LayoutCatalog.Rows.SelectMany(r => r)); }
            catch { faces = new(); }
            _cache[klid] = faces;
        }
        faces ??= new();

        // Largura de cada fileira como no Magic Keyboard (teclas especiais com largura própria).
        string[] leftLabels = { "", "tab", "caps lock", "shift" };
        double[] leftWidths = { 0, 66, 78, 100 };
        string[] rightLabels = { "delete", "", "return", "shift" };
        double[] rightWidths = { 70, 0, 84, 122 };

        for (int r = 0; r < LayoutCatalog.Rows.Length; r++)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            if (leftWidths[r] > 0) row.Children.Add(SpecialKey(leftLabels[r], leftWidths[r], HorizontalAlignment.Left));
            foreach (var sc in LayoutCatalog.Rows[r])
                row.Children.Add(CharKey(faces.TryGetValue(sc, out var f) ? f : default));
            if (rightWidths[r] > 0) row.Children.Add(SpecialKey(rightLabels[r], rightWidths[r], HorizontalAlignment.Right));
            KeyboardPanel.Children.Add(row);
        }

        var bottom = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (label, w) in new[] { ("fn", 44.0), ("control", 44.0), ("option", 44.0), ("command", 58.0) })
            bottom.Children.Add(SpecialKey(label, w, HorizontalAlignment.Left));
        bottom.Children.Add(SpecialKey("", 232, HorizontalAlignment.Center));
        foreach (var (label, w) in new[] { ("command", 58.0), ("option", 44.0) })
            bottom.Children.Add(SpecialKey(label, w, HorizontalAlignment.Left));
        KeyboardPanel.Children.Add(bottom);
    }

    private Border KeyShell(double width, UIElement child) => new()
    {
        Width = width, Height = 44, Margin = new Thickness(0, 0, 4, 0),
        CornerRadius = new CornerRadius(6),
        Background = (Brush)FindResource("CardBg"),
        BorderBrush = (Brush)FindResource("ControlBorder"), BorderThickness = new Thickness(1),
        Child = child,
    };

    private Border SpecialKey(string label, double width, HorizontalAlignment align) => KeyShell(width, new TextBlock
    {
        Text = label, FontSize = 10, Foreground = (Brush)FindResource("TextSecondary"),
        HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 6, 4),
    });

    private Border CharKey(KeyboardLayoutSwitcher.KeyFace f)
    {
        var grid = new Grid();
        string normal = f.Normal ?? "", shift = f.Shift ?? "";
        // Letra: mostra só a maiúscula, como no teclado de verdade.
        if (normal.Length == 1 && char.IsLetter(normal[0]) && shift == normal.ToUpperInvariant())
        {
            normal = shift;
            shift = "";
        }
        grid.Children.Add(Label(shift, HorizontalAlignment.Left, VerticalAlignment.Top, 12));
        grid.Children.Add(Label(normal, HorizontalAlignment.Left, VerticalAlignment.Bottom, 13));
        grid.Children.Add(Label(f.AltGr, HorizontalAlignment.Right, VerticalAlignment.Bottom, 10, secondary: true));
        return KeyShell(44, grid);
    }

    private TextBlock Label(string? text, HorizontalAlignment h, VerticalAlignment v, double size, bool secondary = false)
    {
        text ??= "";
        bool dead = text.EndsWith('*');
        if (dead) text = text[..^1];
        // Letras aparecem maiúsculas só na posição de Shift, como no teclado de verdade.
        return new TextBlock
        {
            Text = text, FontSize = size, HorizontalAlignment = h, VerticalAlignment = v,
            Margin = new Thickness(5, 2, 5, 2),
            FontWeight = dead ? FontWeights.Bold : FontWeights.Normal,
            Foreground = dead ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE8, 0x8A, 0x1A))
                : (Brush)FindResource(secondary ? "TextSecondary" : "TextPrimary"),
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
