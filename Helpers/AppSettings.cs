// ============================================================
// Helpers/AppSettings.cs — Persist user preferences to JSON
// ============================================================
using System.Text.Json;
using BarcodePrinter.Models;

namespace BarcodePrinter.Helpers;

/// <summary>
/// Saves and loads user preferences (last file path, printer name, label size)
/// to a JSON file next to the EXE so settings survive restarts.
/// </summary>
public class AppSettings
{
    // ── Persisted fields ─────────────────────────────────────
    public string LastFilePath    { get; set; } = string.Empty;
    public string PrinterName     { get; set; } = string.Empty;
    public LabelSettings Label    { get; set; } = new();

    // ── Storage location ─────────────────────────────────────
    private static readonly string SettingsPath =
        Path.Combine(AppContext.BaseDirectory, "settings.json");

    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        WriteIndented = true
    };

    // ── Load ─────────────────────────────────────────────────
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json, _jsonOpts)
                       ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not load settings: {ex.Message}");
        }
        return new AppSettings();
    }

    // ── Save ─────────────────────────────────────────────────
    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(this, _jsonOpts);
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not save settings: {ex.Message}");
        }
    }
}
