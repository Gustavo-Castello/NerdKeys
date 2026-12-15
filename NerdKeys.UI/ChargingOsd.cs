using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using NerdKeys.Core;
using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Path = System.Windows.Shapes.Path;

namespace NerdKeys.UI;

/// <summary>
/// Aviso "teclado carregando": pílula no estilo dos indicadores do Windows 11 (mesma posição,
/// raio, cores e animação do indicador de brilho), com uma bateria desenhada que enche com
/// pulso suave, um raio, o texto "Carregando / Magic Keyboard" e a porcentagem à direita.
/// Segue o tema claro/escuro e a cor de destaque do Windows. Não rouba o foco, deixa os
/// cliques passarem e some sozinho descendo para dentro da barra de tarefas.
/// </summary>
public sealed class ChargingOsd : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x20;
    private const int WS_EX_TOOLWINDOW = 0x80;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private const double PillWidth = 248;
    private const double PillHeight = 56;
    private const double PillRadius = 8;
    private const double ShadowMargin = 12;
    private const double GapAboveTaskbar = 13;
    private const double BodyWidth = 38;
    private const double BodyHeight = 18;

    private static readonly Duration FadeIn = new(TimeSpan.FromMilliseconds(220));
    private static readonly Duration SlideOut = new(TimeSpan.FromMilliseconds(170));
    private static readonly TimeSpan ShowTime = TimeSpan.FromMilliseconds(3200);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    private readonly Grid _root = new();
    private readonly Border _card;
    private readonly Border _bodyOutline;
    private readonly Border _fill;
    private readonly Border _nub;
    private readonly Path _bolt;
    private readonly TextBlock _title;
    private readonly TextBlock _subtitle;
    private readonly TextBlock _percent;
    private readonly TranslateTransform _slide = new(0, 0);
    private readonly DispatcherTimer _hideTimer;
    private bool _hiding;

    public ChargingOsd()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;

        // --- bateria desenhada: corpo com contorno, miolo que enche, ponta e raio por cima ---
        _fill = new Border
        {
            CornerRadius = new CornerRadius(2.5),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(2.5),
            Height = BodyHeight - 7,
        };
        _bodyOutline = new Border
        {
            Width = BodyWidth,
            Height = BodyHeight,
            CornerRadius = new CornerRadius(5),
            BorderThickness = new Thickness(1.5),
            Child = _fill,
        };
        _nub = new Border
        {
            Width = 3,
            Height = 7,
            CornerRadius = new CornerRadius(0, 2, 2, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(BodyWidth + 1, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        _bolt = new Path
        {
            Data = Geometry.Parse("M 6.5,0 L 0.5,8 L 4.6,8 L 3.2,14 L 9.5,5.6 L 5.3,5.6 Z"),
            Stretch = Stretch.Uniform,
            Width = 8,
            Height = 12,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness((BodyWidth - 8) / 2.0, 0, 0, 0),
            StrokeThickness = 0.8,
            StrokeLineJoin = PenLineJoin.Round,
        };
        var battery = new Grid
        {
            Width = BodyWidth + 5,
            Height = BodyHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(17, 0, 0, 0),
        };
        battery.Children.Add(_bodyOutline);
        battery.Children.Add(_nub);
        battery.Children.Add(_bolt);

        _title = new TextBlock
        {
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
        };
        _subtitle = new TextBlock
        {
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontSize = 12,
            Margin = new Thickness(0, 1, 0, 0),
        };
        var texts = new StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(17 + BodyWidth + 5 + 14, 0, 0, 1),
        };
        texts.Children.Add(_title);
        texts.Children.Add(_subtitle);

        _percent = new TextBlock
        {
            FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI"),
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 17, 1),
        };

        var row = new Grid();
        row.Children.Add(battery);
        row.Children.Add(texts);
        row.Children.Add(_percent);

        _card = new Border
        {
            Width = PillWidth,
            Height = PillHeight,
            CornerRadius = new CornerRadius(PillRadius),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(ShadowMargin),
            RenderTransform = _slide,
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 2, Opacity = 0.30, Direction = 270 },
            Child = row,
        };
        _root.Children.Add(_card);
        Content = _root;
        DependencyPropertyDescriptor.FromProperty(TopProperty, typeof(Window)).AddValueChanged(this, UpdateClip);

        _hideTimer = new DispatcherTimer { Interval = ShowTime };
        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); SlideOutAndHide(); };

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        };
    }

    /// <summary>Mostra o aviso de carga; <paramref name="percent"/> null = ainda sem leitura.</summary>
    public void ShowCharging(int? percent)
    {
        ApplyTheme();

        bool full = percent is >= 100;
        _title.Text = full ? Loc.T("osd.full") : Loc.T("osd.charging");
        _subtitle.Text = Loc.T("osd.keyboard");
        _percent.Text = percent is int p ? p.ToString(CultureInfo.InvariantCulture) + "%" : "";

        double inner = BodyWidth - 3 - 5; // miolo útil: corpo menos contorno e margem
        int pct = Math.Clamp(percent ?? 100, 0, 100);
        _fill.Width = Math.Max(4, inner * pct / 100.0);
        _fill.Background = new SolidColorBrush(FillColor(pct));

        // Pulso suave no miolo enquanto carrega (parado quando já está cheio).
        _fill.BeginAnimation(OpacityProperty, null);
        _bolt.BeginAnimation(OpacityProperty, null);
        if (!full)
        {
            var pulse = new DoubleAnimation(1.0, 0.55, new Duration(TimeSpan.FromMilliseconds(900)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            _fill.BeginAnimation(OpacityProperty, pulse);
        }

        _hideTimer.Stop();
        _hideTimer.Start();

        bool wasHidden = !IsVisible || _hiding;
        _hiding = false;
        BeginAnimation(TopProperty, null);
        if (!IsVisible) { Opacity = 0; Show(); }
        UpdateLayout();
        PositionAboveTaskbar();

        if (wasHidden) AnimateIn();
        AnimateBolt();
    }

    // O raio "entra" com um pequeno pop quando o aviso aparece.
    private void AnimateBolt()
    {
        var scale = new ScaleTransform(0.4, 0.4);
        _bolt.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        _bolt.RenderTransform = scale;
        var pop = new DoubleAnimation(0.4, 1.0, new Duration(TimeSpan.FromMilliseconds(380)))
        {
            BeginTime = TimeSpan.FromMilliseconds(120),
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 },
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
    }

    private void PositionAboveTaskbar()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Bottom - ActualHeight + ShadowMargin - GapAboveTaskbar;
    }

    private void AnimateIn()
    {
        _slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, FadeIn)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, FadeIn)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private void SlideOutAndHide()
    {
        _hiding = true;
        var slide = new DoubleAnimation(Top, TaskbarTop() + 2, SlideOut)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn },
        };
        slide.Completed += (_, _) =>
        {
            if (!_hiding) return;
            _hiding = false;
            BeginAnimation(TopProperty, null);
            _root.Clip = null;
            _fill.BeginAnimation(OpacityProperty, null); // para o pulso (sem custo escondido)
            Hide();
        };
        BeginAnimation(TopProperty, slide);
    }

    private void UpdateClip(object? sender, EventArgs e)
    {
        if (!_hiding) { _root.Clip = null; return; }
        double visible = Math.Clamp(TaskbarTop() - Top, 0, ActualHeight);
        _root.Clip = new RectangleGeometry(new Rect(0, 0, ActualWidth, visible));
    }

    private double TaskbarTop()
    {
        double fallback = SystemParameters.WorkArea.Bottom;
        try
        {
            IntPtr tray = FindWindow("Shell_TrayWnd", null);
            if (tray == IntPtr.Zero || !GetWindowRect(tray, out RECT r)) return fallback;
            double scale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;
            return r.Top * scale;
        }
        catch { return fallback; }
    }

    // Verde do carregamento (como o ícone de bateria do Windows); vermelho/âmbar só se muito baixa.
    private Color FillColor(int pct)
    {
        bool light = BrightnessOsd.IsLightTheme();
        if (pct <= 10) return light ? Color.FromRgb(0xC4, 0x2B, 0x1C) : Color.FromRgb(0xFF, 0x99, 0xA4);
        return light ? Color.FromRgb(0x0F, 0x7B, 0x0F) : Color.FromRgb(0x6C, 0xCB, 0x5F);
    }

    private void ApplyTheme()
    {
        bool light = BrightnessOsd.IsLightTheme();
        var fg = light ? Color.FromRgb(0x1A, 0x1A, 0x1A) : Colors.White;
        var sub = light ? Color.FromArgb(0x9E, 0, 0, 0) : Color.FromArgb(0xC5, 0xFF, 0xFF, 0xFF);
        var outline = light ? Color.FromArgb(0x8A, 0, 0, 0) : Color.FromArgb(0xB0, 0xFF, 0xFF, 0xFF);

        _card.Background = new SolidColorBrush(light ? Color.FromRgb(0xF9, 0xF9, 0xF9) : Color.FromRgb(0x2D, 0x2D, 0x2D));
        _card.BorderBrush = new SolidColorBrush(light ? Color.FromArgb(0x24, 0, 0, 0) : Color.FromArgb(0x66, 0, 0, 0));
        _bodyOutline.BorderBrush = new SolidColorBrush(outline);
        _nub.Background = new SolidColorBrush(outline);
        _bolt.Fill = new SolidColorBrush(light ? Colors.White : Color.FromRgb(0x1A, 0x1A, 0x1A));
        _bolt.Stroke = new SolidColorBrush(light ? Color.FromRgb(0x1A, 0x1A, 0x1A) : Colors.White);
        _title.Foreground = new SolidColorBrush(fg);
        _subtitle.Foreground = new SolidColorBrush(sub);
        _percent.Foreground = new SolidColorBrush(fg);
    }
}
