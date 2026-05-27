using System.Windows;
using System.Windows.Media;

namespace SnapFrame.UI;

public partial class TrayMenuWindow : Window
{
    internal event EventHandler? ToggleClicked;
    internal event EventHandler? SettingsClicked;
    internal event EventHandler? ExitClicked;

    private bool _snapActive = true;

    internal bool SnapActive
    {
        get => _snapActive;
        set
        {
            _snapActive = value;
            if (IsLoaded)
            {
                ApplyActiveState();
            }
        }
    }

    public TrayMenuWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyActiveState();
        Deactivated += (_, _) => Hide();
    }

    private void ApplyActiveState()
    {
        ActiveDot.Fill = _snapActive
            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0x9F, 0xFF))
            : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4A, 0x49, 0x58));

        ToggleLabel.Foreground = _snapActive
            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xEA, 0xEA, 0xEF))
            : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x7A, 0x7A, 0x8E));
    }

    internal void ShowAtCursor(double screenX, double screenY)
    {
        SnapActive = _snapActive;

        Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        double w = DesiredSize.Width > 10 ? DesiredSize.Width : 240;
        double h = DesiredSize.Height > 10 ? DesiredSize.Height : 170;

        Left = screenX - w;
        Top = screenY - h - 4;

        Show();
        Activate();
    }

    private void Toggle_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        ToggleClicked?.Invoke(this, EventArgs.Empty);
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        SettingsClicked?.Invoke(this, EventArgs.Empty);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        ExitClicked?.Invoke(this, EventArgs.Empty);
    }
}
