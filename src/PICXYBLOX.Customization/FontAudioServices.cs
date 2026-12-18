using System.IO;
using Microsoft.Win32;
using PICXYBLOX.Core.Results;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Customization;

/// <summary>
/// Font Manager: discovery of installed fonts (system + per-user), import of TTF/OTF,
/// removal of user-installed fonts, favorites and collections. Roblox-specific font
/// support status is reported truthfully (see RobloxFontSupportStatus).
/// </summary>
public class FontService
{
    private readonly Storage.ActivityLogRepository _log;
    public FontService(Storage.ActivityLogRepository log) => _log = log;

    public List<FontInfo> GetInstalledFonts()
    {
        var fonts = new List<FontInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void ScanKey(RegistryKey root, string path, FontSource source)
        {
            try
            {
                using var key = root.OpenSubKey(path, writable: false);
                if (key is null) return;
                foreach (var valueName in key.GetValueNames())
                {
                    var family = valueName.Trim();
                    // Registry value names look like "Arial (TrueType)".
                    var idx = family.IndexOf(" (", StringComparison.Ordinal);
                    if (idx > 0) family = family[..idx];
                    if (string.IsNullOrWhiteSpace(family) || !seen.Add(family)) continue;
                    var file = key.GetValue(valueName)?.ToString() ?? string.Empty;
                    fonts.Add(new FontInfo { FamilyName = family, FilePath = file, Source = source });
                }
            }
            catch { /* registry unreadable — skipped honestly */ }
        }

        ScanKey(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts", FontSource.System);
        ScanKey(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts", FontSource.UserInstalled);
        return fonts.OrderBy(f => f.FamilyName).ToList();
    }

    /// <summary>Imports a TTF/OTF to the per-user font directory (supported Windows mechanism).</summary>
    public Result ImportFont(string fontFilePath)
    {
        if (!File.Exists(fontFilePath)) return Result.Fail("Font file not found.");
        var ext = Path.GetExtension(fontFilePath).ToLowerInvariant();
        if (ext is not (".ttf" or ".otf" or ".ttc")) return Result.Fail("Only TTF, OTF and TTC files are supported.");

        try
        {
            var userFonts = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Windows", "Fonts");
            Directory.CreateDirectory(userFonts);
            var dest = Path.Combine(userFonts, Path.GetFileName(fontFilePath));
            File.Copy(fontFilePath, dest, overwrite: true);

            var family = Path.GetFileNameWithoutExtension(fontFilePath);
            using var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts");
            key.SetValue($"{family} (TrueType)", dest);
            _log.Add("FontManager", "ImportFont", $"Imported '{family}' from {fontFilePath}.");
            return Result.Ok($"Font '{family}' imported for the current user.");
        }
        catch (Exception ex)
        {
            return Result.Fail($"Import failed: {ex.Message}", ex);
        }
    }

    public Result RemoveUserFont(string familyName)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts", writable: true);
            if (key is null) return Result.Fail("User font registry not available.");
            string? found = null;
            foreach (var name in key.GetValueNames())
            {
                if (name.StartsWith(familyName, StringComparison.OrdinalIgnoreCase)) { found = name; break; }
            }
            if (found is null) return Result.Fail("Font is not a user-installed font (system fonts cannot be removed here).");
            var file = key.GetValue(found)?.ToString();
            key.DeleteValue(found, throwOnMissingValue: false);
            if (!string.IsNullOrWhiteSpace(file) && File.Exists(file))
            {
                try { File.Delete(file); } catch { /* file locked — registry entry already removed */ }
            }
            _log.Add("FontManager", "RemoveFont", $"Removed user font '{familyName}'.");
            return Result.Ok($"Font '{familyName}' removed.");
        }
        catch (Exception ex)
        {
            return Result.Fail($"Removal failed: {ex.Message}", ex);
        }
    }

    public List<FontInfo> Search(List<FontInfo> fonts, string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return fonts;
        return fonts.Where(f => f.FamilyName.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>Truthful Roblox font support status — never claims success without verification.</summary>
    public RobloxFontSupportStatus GetRobloxSupportStatus() => new();
}

/// <summary>Audio Manager: device detection, default device management and volume profiles.</summary>
public class AudioService
{
    private readonly Storage.ActivityLogRepository _log;
    public AudioService(Storage.ActivityLogRepository log) => _log = log;

    public List<AudioDeviceInfo> GetPlaybackDevices()
    {
        var list = new List<AudioDeviceInfo>();
        try
        {
            var enumerator = new NAudio.CoreAudioApi.MMDeviceEnumerator();
            var defaultDevice = enumerator.GetDefaultAudioEndpoint(
                NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
            foreach (var device in enumerator.EnumerateAudioEndPoints(
                NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.DeviceState.Active))
            {
                list.Add(new AudioDeviceInfo
                {
                    Id = device.ID,
                    FriendlyName = device.FriendlyName,
                    IsDefault = device.ID == defaultDevice.ID,
                    IsEnabled = true
                });
            }
        }
        catch (Exception ex)
        {
            _log.Add("Audio", "EnumerateDevices", ex.Message, Domain.Enums.LogLevel.Warning);
        }
        return list;
    }

    public float GetMasterVolume()
    {
        try
        {
            var enumerator = new NAudio.CoreAudioApi.MMDeviceEnumerator();
            var device = enumerator.GetDefaultAudioEndpoint(
                NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
            return device.AudioEndpointVolume.MasterVolumeLevelScalar;
        }
        catch { return -1f; }
    }

    public bool SetMasterVolume(float level)
    {
        try
        {
            var enumerator = new NAudio.CoreAudioApi.MMDeviceEnumerator();
            var device = enumerator.GetDefaultAudioEndpoint(
                NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
            device.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(level, 0f, 1f);
            _log.Add("Audio", "SetVolume", $"Master volume set to {Math.Round(level * 100)}%.");
            return true;
        }
        catch (Exception ex)
        {
            _log.Add("Audio", "SetVolume", ex.Message, Domain.Enums.LogLevel.Error);
            return false;
        }
    }
}
