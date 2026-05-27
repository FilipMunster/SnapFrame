using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using SnapFrame.Models;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfCursors = System.Windows.Input.Cursors;

namespace SnapFrame.UI;

public partial class SettingsWindow : Window
{
    internal AppSettings Result { get; private set; }

    private static readonly string[] ColorPresets =
    [
        "#4A9FFF", "#FF6B6B", "#51CF66", "#FFD43B",
        "#FF922B", "#CC5DE8", "#20C997", "#F06595",
    ];

    public SettingsWindow(AppSettings current)
    {
        InitializeComponent();
        Result = current;
        Loaded += (_, _) => LoadSettings(current);
    }

    private void LoadSettings(AppSettings s)
    {
        BuildSwatches(s.RectColor);

        foreach (ComboBoxItem item in HotkeyCombo.Items)
        {
            if (item.Tag?.ToString() == s.Hotkey)
            {
                HotkeyCombo.SelectedItem = item;
                break;
            }
        }

        if (HotkeyCombo.SelectedItem is null)
        {
            HotkeyCombo.SelectedIndex = 0;
        }

        ThicknessSlider.Value = s.StrokeThickness;
        OpacitySlider.Value = s.FillOpacity * 100;
        AutostartCheck.IsChecked = s.RunAtStartup;

        // Set color last so TextChanged fires after swatches are built
        ColorBox.Text = s.RectColor;
    }

    private void BuildSwatches(string activeColor)
    {
        SwatchPanel.Children.Clear();
        foreach (string hex in ColorPresets)
        {
            bool isActive = string.Equals(hex, activeColor, StringComparison.OrdinalIgnoreCase);
            Border swatch = CreateSwatch(hex, isActive);
            SwatchPanel.Children.Add(swatch);
        }
    }

    private Border CreateSwatch(string hex, bool selected)
    {
        System.Windows.Media.Color c = ParseColor(hex);
        Border outer = new()
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(7),
            Margin = new Thickness(0, 0, 6, 0),
            BorderThickness = new Thickness(selected ? 2.5 : 0),
            BorderBrush = selected ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0x9F, 0xFF)) : WpfBrushes.Transparent,
            Cursor = WpfCursors.Hand,
            Tag = hex,
            ToolTip = hex,
            Background = new SolidColorBrush(c),
        };
        outer.MouseLeftButtonDown += Swatch_Click;
        return outer;
    }

    private void Swatch_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border b && b.Tag is string hex)
        {
            ColorBox.Text = hex;
        }
    }

    private void ColorBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        string text = ColorBox.Text.Trim();
        if (text.StartsWith('#') && text.Length == 7)
        {
            try
            {
                System.Windows.Media.Color c = ParseColor(text);
                ColorPreview.Background = new SolidColorBrush(c);

                // Highlight matching swatch
                foreach (UIElement child in SwatchPanel.Children)
                {
                    if (child is Border b)
                    {
                        bool match = string.Equals(b.Tag?.ToString(), text, StringComparison.OrdinalIgnoreCase);
                        b.BorderThickness = new Thickness(match ? 2.5 : 0);
                        b.BorderBrush = match
                            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0x9F, 0xFF))
                            : WpfBrushes.Transparent;
                    }
                }
            }
            catch { }
        }
    }

    private void ThicknessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (ThicknessLabel is not null)
        {
            ThicknessLabel.Text = $"{(int)ThicknessSlider.Value} px";
        }
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OpacityLabel is not null)
        {
            OpacityLabel.Text = $"{(int)OpacitySlider.Value} %";
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        string color = ColorBox.Text.Trim();
        if (!color.StartsWith('#') || color.Length != 7)
        {
            System.Windows.MessageBox.Show(
                "Zadejte barvu ve formátu #RRGGBB.",
                "Neplatná barva",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        string hotkey = (HotkeyCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "WinAlt";

        Result = new AppSettings
        {
            Hotkey = hotkey,
            RectColor = color,
            StrokeThickness = (int)ThicknessSlider.Value,
            FillOpacity = OpacitySlider.Value / 100.0,
            RunAtStartup = AutostartCheck.IsChecked == true,
        };

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static System.Windows.Media.Color ParseColor(string hex)
    {
        try
        {
            return (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            return System.Windows.Media.Color.FromRgb(0x4A, 0x9F, 0xFF);
        }
    }
}
