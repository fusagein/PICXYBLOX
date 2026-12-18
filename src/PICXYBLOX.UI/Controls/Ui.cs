using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PICXYBLOX.UI.Controls;

/// <summary>Reusable component factories for the PICXYBLOX design system (code-side helpers).</summary>
public static class Ui
{
    public static readonly FontFamily Font = new("Inter, Segoe UI Variable, Segoe UI, sans-serif");

    public static Brush Brush(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)!);

    public static TextBlock Title(string text) => new()
    {
        Text = text,
        FontFamily = Font,
        FontSize = 28,
        FontWeight = FontWeights.SemiBold,
        Foreground = Brush("#F4F4F0")
    };

    public static TextBlock SectionTitle(string text) => new()
    {
        Text = text,
        FontFamily = Font,
        FontSize = 18,
        FontWeight = FontWeights.SemiBold,
        Foreground = Brush("#F4F4F0")
    };

    public static TextBlock Body(string text) => new()
    {
        Text = text,
        FontFamily = Font,
        FontSize = 13,
        Foreground = Brush("#E3E3DC"),
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBlock Muted(string text) => new()
    {
        Text = text,
        FontFamily = Font,
        FontSize = 12,
        Foreground = Brush("#9A9A94"),
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBlock Caption(string text) => new()
    {
        Text = text,
        FontFamily = Font,
        FontSize = 11,
        Foreground = Brush("#9A9A94")
    };

    public static Border Card(UIElement child, double padding = 20) => new()
    {
        Background = Brush("#1B1B1B"),
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(padding),
        BorderBrush = Brush("#2A2A2A"),
        BorderThickness = new Thickness(1),
        Child = child
    };

    public static Border InnerCard(UIElement child) => new()
    {
        Background = Brush("#202020"),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(14),
        Child = child
    };

    public static Button PrimaryButton(string text, RoutedEventHandler? onClick = null)
    {
        var b = new Button
        {
            Content = text,
            FontFamily = Font,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("#0B0B14"),
            Background = Brush("#A78BFA"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(18, 10, 18, 10),
            Cursor = System.Windows.Input.Cursors.Hand,
            Margin = new Thickness(0, 0, 8, 0)
        };
        if (onClick is not null) b.Click += onClick;
        return b;
    }

    public static Button SecondaryButton(string text, RoutedEventHandler? onClick = null)
    {
        var b = new Button
        {
            Content = text,
            FontFamily = Font,
            FontSize = 13,
            Foreground = Brush("#F4F4F0"),
            Background = Brush("#202020"),
            BorderBrush = Brush("#2A2A2A"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 9, 16, 9),
            Cursor = System.Windows.Input.Cursors.Hand,
            Margin = new Thickness(0, 0, 8, 0)
        };
        if (onClick is not null) b.Click += onClick;
        return b;
    }

    public static StackPanel Row(string label, UIElement control)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 6) };
        panel.Children.Add(new TextBlock
        {
            Text = label,
            FontFamily = Font,
            FontSize = 13,
            Foreground = Brush("#EDEDE8"),
            VerticalAlignment = VerticalAlignment.Center,
            Width = 220
        });
        if (control is FrameworkElement fe) fe.VerticalAlignment = VerticalAlignment.Center;
        panel.Children.Add(control);
        return panel;
    }

    public static ToggleButton Toggle(bool isChecked, RoutedEventHandler onChanged)
    {
        var t = new ToggleButton
        {
            Width = 42,
            Height = 22,
            IsChecked = isChecked,
            Cursor = System.Windows.Input.Cursors.Hand
        };
        t.Click += onChanged;
        return t;
    }

    public static TextBox Input(string placeholder = "")
    {
        return new TextBox
        {
            FontFamily = Font,
            FontSize = 13,
            Foreground = Brush("#F4F4F0"),
            Background = Brush("#202020"),
            BorderBrush = Brush("#2A2A2A"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 9, 12, 9),
            MinWidth = 240
        };
    }

    /// <summary>Metric card used across Dashboard and Performance pages.</summary>
    public static Border MetricCard(string label, string value, string sub = "")
    {
        var sp = new StackPanel();
        sp.Children.Add(Caption(label));
        sp.Children.Add(new TextBlock
        {
            Text = value,
            FontFamily = Font,
            FontSize = 24,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("#F4F4F0"),
            Margin = new Thickness(0, 4, 0, 0)
        });
        if (!string.IsNullOrEmpty(sub)) sp.Children.Add(Caption(sub));
        return Card(sp, 16);
    }

    /// <summary>Honest empty state — used instead of fake content.</summary>
    public static Border EmptyState(string emoji, string title, string message)
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock { Text = emoji, FontSize = 40, HorizontalAlignment = HorizontalAlignment.Center });
        sp.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = Font,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush("#F4F4F0"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 4)
        });
        sp.Children.Add(new TextBlock
        {
            Text = message,
            FontFamily = Font,
            FontSize = 12,
            Foreground = Brush("#9A9A94"),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            MaxWidth = 360
        });
        return Card(sp, 32);
    }

    /// <summary>Compatibility chip: SUPPORTED / CONDITIONAL / UNSUPPORTED.</summary>
    public static Border CompatChip(string level)
    {
        var (bg, fg, text) = level.ToUpperInvariant() switch
        {
            "SUPPORTED" => ("#1E3A26", "#46A758", "SUPPORTED"),
            "CONDITIONAL" => ("#3A3018", "#F5A623", "CONDITIONAL"),
            _ => ("#3A1E1E", "#E5484D", "UNSUPPORTED")
        };
        return new Border
        {
            Background = Brush(bg),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 3, 8, 3),
            Child = new TextBlock
            {
                Text = text,
                FontFamily = Font,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = Brush(fg)
            }
        };
    }

    /// <summary>Status dot + label (process states, install states).</summary>
    public static StackPanel StatusLine(bool ok, string text)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = Brush(ok ? "#46A758" : "#E5484D"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        });
        sp.Children.Add(Body(text));
        return sp;
    }
}
