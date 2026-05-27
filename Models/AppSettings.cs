namespace SnapFrame.Models;

public class AppSettings
{
    public string Hotkey { get; set; } = "WinAlt";
    public string RectColor { get; set; } = "#4A9FFF";
    public int StrokeThickness { get; set; } = 2;
    public double FillOpacity { get; set; } = 0.12;
    public bool RunAtStartup { get; set; } = false;
}
