using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using SnapFrame.Models;

namespace SnapFrame.Core;

internal sealed class SettingsManager
{
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnapFrame");

    private static readonly string SettingsFile = Path.Combine(SettingsDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal AppSettings Load()
    {
        if (!File.Exists(SettingsFile))
        {
            return new AppSettings();
        }

        try
        {
            string json = File.ReadAllText(SettingsFile);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    internal void Save(AppSettings settings)
    {
        Directory.CreateDirectory(SettingsDir);
        string json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsFile, json);
    }

    internal void ApplyAutostart(bool enable, string exePath)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);

        if (key is null)
        {
            return;
        }

        if (enable)
        {
            key.SetValue("SnapFrame", $"\"{exePath}\"");
        }
        else
        {
            key.DeleteValue("SnapFrame", throwOnMissingValue: false);
        }
    }
}
