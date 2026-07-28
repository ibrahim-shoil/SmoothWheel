// SmoothWheel — smooth, trackpad-style scrolling for Windows mouse wheels.
// Copyright (C) 2026 ibrahim-shoil
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmoothWheel;

public enum MatchMode
{
    Equals,
    Contains
}

public sealed class AppProfile
{
    public string ProcessName { get; set; } = "";
    public MatchMode Match { get; set; } = MatchMode.Equals;
    public bool Enabled { get; set; } = true;
    public bool DisableSmoothing { get; set; } = true;

    // Overrides
    public bool OverrideDuration { get; set; }
    public int DurationMs { get; set; } = 100;

    public bool OverrideSpeed { get; set; }
    public double SpeedFactor { get; set; } = 1.5;

    public bool OverrideMaxVel { get; set; }
    public double MaxVelocity { get; set; } = 3.0;

    public bool OverridePrecision { get; set; }
    public int Precision { get; set; } = 12;

    public bool OverrideInvert { get; set; }
    public bool InvertDirection { get; set; } = true;

    public AppProfile Clone()
    {
        return new AppProfile
        {
            ProcessName = ProcessName,
            Match = Match,
            Enabled = Enabled,
            DisableSmoothing = DisableSmoothing,
            OverrideDuration = OverrideDuration,
            DurationMs = DurationMs,
            OverrideSpeed = OverrideSpeed,
            SpeedFactor = SpeedFactor,
            OverrideMaxVel = OverrideMaxVel,
            MaxVelocity = MaxVelocity,
            OverridePrecision = OverridePrecision,
            Precision = Precision,
            OverrideInvert = OverrideInvert,
            InvertDirection = InvertDirection
        };
    }

    public string GetBehaviorSummary()
    {
        if (DisableSmoothing) return "Disable";
        return "Custom tuning";
    }

    /// <summary>
    /// Clamp overridden values into the same bounds as global settings, and normalize
    /// the process name so a pasted full path or "foo.exe" becomes "foo" — the form
    /// the matcher uses. Prevents hand-edited extreme values from breaking scrolling.
    /// </summary>
    public void Clamp()
    {
        ProcessName = NormalizeProcessName(ProcessName);
        DurationMs = Math.Clamp(DurationMs, 40, 1000);
        Precision = Math.Clamp(Precision, 2, 64);
        SpeedFactor = Math.Clamp(SpeedFactor, 0.25, 5.0);
    }

    /// <summary>
    /// Reduce whatever was typed/pasted into the bare process name we match against:
    /// "C:\Program Files\Adobe\AfterFX.exe" or "AfterFX.exe" → "AfterFX". Empty stays
    /// empty so required-field validation still fires.
    /// </summary>
    public static string NormalizeProcessName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string name = Path.GetFileNameWithoutExtension(raw.Trim());
        return name ?? "";
    }
}

/// <summary>
/// Persisted user settings. Stored as JSON in
/// <c>%AppData%\SmoothWheel\config.json</c> so they survive restarts.
/// </summary>
public sealed class Config
{
    public bool Enabled { get; set; } = true;
    public List<AppProfile> Profiles { get; set; } = new();

    /// <summary>Time constant of the inertial glide, in milliseconds. Smaller = snappier stop; larger = lazier coast.</summary>
    public int SmoothnessDurationMs { get; set; } = 100;

    /// <summary>
    /// Independent speed multiplier. Scales how far/fast one notch travels without
    /// changing the glide duration (feel of deceleration). 1.0 = one notch-distance
    /// per notch; higher = faster, more distance per flick.
    /// </summary>
    public double SpeedFactor { get; set; } = 1.5;

    /// <summary>
    /// Maximum scroll velocity, in notches-per-time. Caps how much momentum fast
    /// scrolling can build so it never runs away and stays controllable — a real
    /// trackpad has a max speed (your finger can only move so fast). Without this,
    /// rapid same-direction flicks sum without limit and the page flies off,
    /// making new input imperceptible while it coasts. Default 3 = up to ~3 notches'
    /// worth of velocity at once.
    /// </summary>
    public double MaxVelocity { get; set; } = 3.0;

    /// <summary>Number of micro-steps a single notch is split into. Lower = fewer, larger events (quieter); higher = finer.</summary>
    public int Precision { get; set; } = 12;

    /// <summary>Flip scroll direction (natural-scroll style). On by default per user preference.</summary>
    public bool InvertDirection { get; set; } = true;

    /// <summary>Virtual-key code for the enable/disable hotkey (default 'S').</summary>
    public int HotkeyVk { get; set; } = 0x53; // 'S'

    /// <summary>Modifier flags (MOD_CONTROL | MOD_ALT etc.) for the toggle hotkey.</summary>
    public uint HotkeyModifiers { get; set; } = NativeMethods.ModControl | NativeMethods.ModAlt;

    public bool StartWithWindows { get; set; } = false;

    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SmoothWheel");

    private static readonly string FilePath = Path.Combine(DirectoryPath, "config.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static Config Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var cfg = JsonSerializer.Deserialize<Config>(json, JsonOptions);
                if (cfg != null)
                {
                    // Snapshot profile names BEFORE clamping so we can detect whether
                    // normalization fixed anything (e.g. a full path saved by an older
                    // build). Only re-save if it did, to avoid needless writes.
                    var before = cfg.Profiles.Select(p => p.ProcessName).ToList();
                    cfg.Clamp();
                    bool changed = cfg.Profiles
                        .Zip(before)
                        .Any(pair => !string.Equals(pair.First.ProcessName, pair.Second, StringComparison.Ordinal));
                    if (changed) cfg.Save();
                    return cfg;
                }
            }
        }
        catch
        {
            // Corrupt or unreadable config — fall back to defaults silently rather
            // than blocking the app. The next Save() will rewrite a clean file.
        }
        return new Config();
    }

    public void Save()
    {
        try
        {
            Clamp();
            Directory.CreateDirectory(DirectoryPath);
            var json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(FilePath, json);
        }
        catch
        {
            // Settings persistence is best-effort; never crash the utility over it.
        }
    }

    /// <summary>Keep stored values inside sane bounds so a hand-edited file can't break scrolling.</summary>
    private void Clamp()
    {
        SmoothnessDurationMs = Math.Clamp(SmoothnessDurationMs, 40, 1000);
        Precision = Math.Clamp(Precision, 2, 64);
        // Clamp each profile's overrides + normalize its process name.
        foreach (var p in Profiles ?? new()) p.Clamp();
    }
}
