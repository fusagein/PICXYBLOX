using System.Windows;
using System.Windows.Controls;
using PICXYBLOX.App.Services;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.UI.Controls;

namespace PICXYBLOX.App.Pages;

// ================= CUSTOMIZATION DASHBOARD =================
public class CustomizationDashboardPage : PageScaffold
{
    public CustomizationDashboardPage() : base("🎛️", "Customization Dashboard", "Central hub of the Roblox Customization Engine — every module shows its true compatibility status.")
    {
        var engine = ServiceLocator.Get<Customization.CustomizationEngine>();
        var modules = engine.GetModules();

        foreach (var mod in modules)
        {
            var card = Section($"{mod.Title}");
            var panel = new StackPanel();
            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(Ui.CompatChip(mod.Compatibility.ToString()));
            header.Children.Add(new TextBlock
            {
                Text = $"  {mod.CurrentState}",
                FontFamily = Ui.Font,
                FontSize = 12,
                Foreground = Ui.Brush("#E3E3DC"),
                VerticalAlignment = VerticalAlignment.Center
            });
            panel.Children.Add(header);
            panel.Children.Add(Ui.Muted(mod.Description));
            panel.Children.Add(Ui.Muted($"ℹ️ {mod.StateDetail}"));
            var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            actions.Children.Add(Ui.SecondaryButton("Reset to defaults", (_, _) =>
            {
                var result = engine.ResetModule(mod.Id);
                MessageBox.Show(result.Message, "PICXYBLOX");
            }));
            panel.Children.Add(actions);
            ((StackPanel)card.Child).Children.Add(panel);
        }
    }
}

// ================= FONT MANAGER =================
public class FontManagerPage : PageScaffold
{
    public FontManagerPage() : base("🔤", "Font Manager", "Discover, preview, organize and manage fonts — with truthful Roblox font support status.")
    {
        var fontService = ServiceLocator.Get<Customization.FontService>();

        // Roblox support status — honest classification
        var status = fontService.GetRobloxSupportStatus();
        var statusCard = Section("🎯 Roblox Font Support Status");
        var statusPanel = new StackPanel();
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Ui.CompatChip(status.RobloxFontReplacement.ToString()));
        row.Children.Add(new TextBlock
        {
            Text = "  Roblox interface font replacement",
            FontFamily = Ui.Font,
            FontSize = 12,
            Foreground = Ui.Brush("#EDEDE8"),
            VerticalAlignment = VerticalAlignment.Center
        });
        statusPanel.Children.Add(row);
        statusPanel.Children.Add(Ui.Muted(status.Explanation));
        statusPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) });
        ((StackPanel)statusCard.Child).Children.Add(statusPanel);
        var legend = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        legend.Children.Add(Ui.StatusLine(true, "Fonts installed on Windows: managed here"));
        ((StackPanel)statusCard.Child).Children.Add(legend);
        ((StackPanel)statusCard.Child).Children.Add(Ui.StatusLine(true, "Fonts used by PICXYBLOX: theme-level, see Application Appearance"));
        ((StackPanel)statusCard.Child).Children.Add(Ui.StatusLine(false, "Fonts actually applied to Roblox: not replaceable through a supported interface"));

        // Font list
        var listCard = Section("📚 Installed Fonts");
        var listPanel = new StackPanel();
        var searchRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var search = Ui.Input("Search fonts…");
        var list = new StackPanel();
        searchRow.Children.Add(search);
        searchRow.Children.Add(Ui.PrimaryButton("🔎 Search", (_, _) => Render(list, fontService.Search(fontService.GetInstalledFonts(), search.Text))));
        searchRow.Children.Add(Ui.SecondaryButton("🔄 Refresh", (_, _) => Render(list, fontService.GetInstalledFonts())));
        listPanel.Children.Add(searchRow);

        var importRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var pathInput = Ui.Input("Path to .ttf / .otf file");
        importRow.Children.Add(pathInput);
        importRow.Children.Add(Ui.PrimaryButton("📥 Import Font", (_, _) =>
        {
            var result = fontService.ImportFont(pathInput.Text.Trim());
            MessageBox.Show(result.Message, "PICXYBLOX");
            Render(list, fontService.GetInstalledFonts());
        }));
        listPanel.Children.Add(importRow);
        listPanel.Children.Add(list);
        Render(list, fontService.GetInstalledFonts());
        ((StackPanel)listCard.Child).Children.Add(listPanel);
    }

    private static void Render(StackPanel target, List<Domain.Models.FontInfo> fonts)
    {
        target.Children.Clear();
        foreach (var font in fonts.Take(60))
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            row.Children.Add(new TextBlock
            {
                Text = "𝗔",
                FontFamily = new System.Windows.Media.FontFamily(font.FamilyName),
                FontSize = 16,
                Foreground = Ui.Brush("#F4F4F0"),
                Width = 32
            });
            row.Children.Add(new TextBlock
            {
                Text = $"{font.FamilyName}  ·  {font.Source}",
                FontFamily = Ui.Font,
                FontSize = 12,
                Foreground = Ui.Brush("#E3E3DC"),
                VerticalAlignment = VerticalAlignment.Center
            });
            target.Children.Add(row);
        }
        if (fonts.Count == 0) target.Children.Add(Ui.Muted("No fonts match."));
    }
}

// ================= GRAPHICS MANAGER =================
public class GraphicsManagerPage : PageScaffold
{
    public GraphicsManagerPage() : base("🖥️", "Graphics Manager", "Resolution profiles and display settings through documented Windows display APIs.")
    {
        var graphics = ServiceLocator.Get<Customization.GraphicsService>();

        var dispCard = Section("🖥️ Detected Displays");
        var dispPanel = new StackPanel();
        foreach (var d in graphics.GetDisplays())
            dispPanel.Children.Add(Ui.StatusLine(true, $"{d.DeviceName} — {d.Width}x{d.Height} @{d.RefreshRateHz}Hz{(d.IsPrimary ? " (primary)" : "")}"));
        if (graphics.GetDisplays().Count == 0)
            dispPanel.Children.Add(Ui.StatusLine(false, "No display information available."));
        ((StackPanel)dispCard.Child).Children.Add(dispPanel);

        var presetCard = Section("🎨 Resolution Profiles");
        var presetPanel = new StackPanel();
        presetPanel.Children.Add(Ui.Muted("Applying a profile changes the Windows display mode (verified supported API)."));
        foreach (var preset in graphics.GetPresets())
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
            row.Children.Add(Ui.SecondaryButton($"Apply {preset.Name} @{preset.RefreshRate}Hz", (_, _) =>
            {
                var result = graphics.ApplyResolution(preset);
                MessageBox.Show(result.Message, "PICXYBLOX");
            }));
            presetPanel.Children.Add(row);
        }
        presetPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) });
        presetPanel.Children.Add(Ui.SecondaryButton("♻️ Restore previous display settings", (_, _) =>
        {
            var result = graphics.RestoreDefaults();
            MessageBox.Show(result.Message, "PICXYBLOX");
        }));
        ((StackPanel)presetCard.Child).Children.Add(presetPanel);
    }
}

// ================= UI CUSTOMIZATION =================
public class UiCustomizationPage : PageScaffold
{
    public UiCustomizationPage() : base("🧩", "UI Customization", "Supported UI scaling and accessibility preferences. Which controls affect Roblox vs PICXYBLOX is always labeled.")
    {
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();
        var roblox = settings.LoadRobloxSettings();

        var scopeCard = Section("🎯 Scope Legend");
        var scopePanel = new StackPanel();
        scopePanel.Children.Add(Ui.Muted("🎮 [ROBLOX] — affects the Roblox experience (Windows-level settings Roblox inherits)."));
        scopePanel.Children.Add(Ui.Muted("◆ [PICXYBLOX] — affects only the PICXYBLOX application."));
        scopePanel.Children.Add(Ui.Muted("No UI code injection is ever performed; protected Roblox resources are never modified."));
        ((StackPanel)scopeCard.Child).Children.Add(scopePanel);

        var scaleCard = Section("🎮 [ROBLOX] UI Scaling Override");
        var scalePanel = new StackPanel();
        scalePanel.Children.Add(Ui.CompatChip("CONDITIONAL"));
        scalePanel.Children.Add(Ui.Muted("Overrides Windows display scaling for the Roblox environment. Availability depends on Windows scaling behavior."));
        scalePanel.Children.Add(Ui.Row("Enable scaling override", Ui.Toggle(roblox.UiScalingOverride, (_, _) =>
        {
            roblox.UiScalingOverride = !roblox.UiScalingOverride;
            settings.SaveRobloxSettings(roblox);
        })));
        var slider = new Slider { Minimum = 0.75, Maximum = 2.0, Value = roblox.UiScale, Width = 260, VerticalAlignment = VerticalAlignment.Center };
        var sliderLabel = Ui.Muted($"Scale: {roblox.UiScale:0.00}x");
        slider.ValueChanged += (_, e) =>
        {
            roblox.UiScale = Math.Round(e.NewValue, 2);
            sliderLabel.Text = $"Scale: {roblox.UiScale:0.00}x";
            settings.SaveRobloxSettings(roblox);
        };
        scalePanel.Children.Add(Ui.Row("UI scale factor", slider));
        scalePanel.Children.Add(sliderLabel);
        ((StackPanel)scaleCard.Child).Children.Add(scalePanel);

        var a11yCard = Section("♿ Accessibility Preferences");
        var a11yPanel = new StackPanel();
        a11yPanel.Children.Add(Ui.Row("High-contrast hint for Roblox sessions", Ui.Toggle(roblox.HighContrastHint, (_, _) =>
        {
            roblox.HighContrastHint = !roblox.HighContrastHint;
            settings.SaveRobloxSettings(roblox);
        })));
        a11yPanel.Children.Add(Ui.Muted("Windows high-contrast themes apply to the whole desktop and are inherited by Roblox."));
        ((StackPanel)a11yCard.Child).Children.Add(a11yPanel);
    }
}

// ================= APPEARANCE MANAGER =================
public class AppearanceManagerPage : PageScaffold
{
    public AppearanceManagerPage() : base("🎨", "Appearance Manager", "Avatar shortcuts, saved outfits and item collections. No unauthorized account automation.")
    {
        var appearance = ServiceLocator.Get<Customization.AppearanceService>();

        var quickCard = Section("⚡ Quick Access (official Roblox tools)");
        var quickPanel = new StackPanel();
        var links = new WrapPanel();
        links.Children.Add(Ui.PrimaryButton("🎨 Open Roblox Avatar Editor", (_, _) => appearance.OpenRobloxAvatarEditor()));
        links.Children.Add(Ui.SecondaryButton("🛒 Catalog", (_, _) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = "https://www.roblox.com/catalog", UseShellExecute = true }); } catch { }
        }));
        quickPanel.Children.Add(links);
        ((StackPanel)quickCard.Child).Children.Add(quickPanel);

        var outfitsCard = Section("👗 Saved Outfits");
        var outfitsPanel = new StackPanel();
        var nameInput = Ui.Input("Outfit name");
        var tagInput = Ui.Input("Tags (comma separated)");
        outfitsPanel.Children.Add(nameInput);
        outfitsPanel.Children.Add(tagInput);
        outfitsPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8) });
        var list = new StackPanel();
        outfitsPanel.Children.Add(Ui.PrimaryButton("💾 Save Outfit", (_, _) =>
        {
            var outfit = new Customization.AppearanceService.Outfit
            {
                Name = nameInput.Text.Trim(),
                Tags = tagInput.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
            };
            var result = appearance.SaveOutfit(outfit);
            MessageBox.Show(result.Message, "PICXYBLOX");
            RenderOutfits(list, appearance);
        }));
        outfitsPanel.Children.Add(list);
        RenderOutfits(list, appearance);
        ((StackPanel)outfitsCard.Child).Children.Add(outfitsPanel);
    }

    private static void RenderOutfits(StackPanel target, Customization.AppearanceService svc)
    {
        target.Children.Clear();
        foreach (var outfit in svc.Outfits)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
            row.Children.Add(Ui.Muted($"👗 {outfit.Name}  ·  tags: {string.Join(", ", outfit.Tags)}  ·  saved {outfit.SavedAt:g}"));
            row.Children.Add(Ui.SecondaryButton("Delete", (_, _) =>
            {
                svc.DeleteOutfit(outfit.Id);
                RenderOutfits(target, svc);
            }));
            target.Children.Add(row);
        }
        if (svc.Outfits.Count == 0) target.Children.Add(Ui.Muted("No outfits saved yet."));
    }
}

// ================= AUDIO MANAGER =================
public class AudioManagerPage : PageScaffold
{
    public AudioManagerPage() : base("🔊", "Audio Manager", "Playback devices, volume control and audio profiles via documented Windows audio APIs.")
    {
        var audio = ServiceLocator.Get<Customization.AudioService>();

        var devCard = Section("🔈 Playback Devices");
        var devPanel = new StackPanel();
        foreach (var dev in audio.GetPlaybackDevices())
            devPanel.Children.Add(Ui.StatusLine(dev.IsDefault, $"{dev.FriendlyName}{(dev.IsDefault ? "  (default)" : "")}"));
        if (audio.GetPlaybackDevices().Count == 0)
            devPanel.Children.Add(Ui.StatusLine(false, "No playback devices detected."));
        ((StackPanel)devCard.Child).Children.Add(devPanel);

        var volCard = Section("🎚️ Master Volume");
        var volPanel = new StackPanel();
        float current = audio.GetMasterVolume();
        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 100,
            Value = current >= 0 ? current * 100 : 50,
            Width = 320,
            VerticalAlignment = VerticalAlignment.Center
        };
        var label = Ui.Muted(current >= 0 ? $"Current volume: {Math.Round(current * 100)}%" : "Volume read unavailable on this system.");
        slider.ValueChanged += (_, e) =>
        {
            label.Text = $"Volume: {Math.Round(e.NewValue)}%";
        };
        volPanel.Children.Add(Ui.Row("Volume", slider));
        volPanel.Children.Add(label);
        volPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) });
        volPanel.Children.Add(Ui.PrimaryButton("Apply Volume", (_, _) =>
        {
            var ok = audio.SetMasterVolume((float)(slider.Value / 100.0));
            MessageBox.Show(ok ? "Volume applied." : "Could not set volume (device unavailable).", "PICXYBLOX");
        }));
        ((StackPanel)volCard.Child).Children.Add(volPanel);

        var scopeCard = Section("🎯 Scope");
        var scopePanel = new StackPanel();
        scopePanel.Children.Add(Ui.CompatChip("SUPPORTED"));
        scopePanel.Children.Add(Ui.Muted("Windows audio settings are managed here. Roblox-specific in-experience audio options remain in the Roblox settings UI."));
        ((StackPanel)scopeCard.Child).Children.Add(scopePanel);
    }
}

// ================= EXPERIENCE PROFILES =================
public class ExperienceProfilesPage : PageScaffold
{
    public ExperienceProfilesPage() : base("🗂️", "Experience Profiles", "Profiles for different Roblox experiences and usage scenarios — create, activate, compare, import/export.")
    {
        var profiles = ServiceLocator.Get<Profiles.ProfileService>();
        var listCard = Section("📋 Profiles");
        var panel = new StackPanel();
        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            Height = 300,
            Background = Ui.Brush("#1B1B1B"),
            Foreground = Ui.Brush("#F4F4F0"),
            RowBackground = Ui.Brush("#1B1B1B"),
            AlternatingRowBackground = Ui.Brush("#151515"),
            BorderBrush = Ui.Brush("#2A2A2A"),
            FontFamily = Ui.Font,
            FontSize = 12
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Kind", Binding = new System.Windows.Data.Binding("Kind") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Description", Binding = new System.Windows.Data.Binding("Description"), Width = 260 });
        grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Active", Binding = new System.Windows.Data.Binding("IsActive") });
        grid.ItemsSource = profiles.GetAll();

        var nameInput = Ui.Input("New profile name");
        var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        actions.Children.Add(Ui.PrimaryButton("➕ Create", (_, _) =>
        {
            var result = profiles.Create(nameInput.Text, ProfileKind.Experience, "Custom experience profile", "{}");
            MessageBox.Show(result.Message, "PICXYBLOX");
            grid.ItemsSource = profiles.GetAll();
        }));
        actions.Children.Add(Ui.SecondaryButton("✅ Activate Selected", (_, _) =>
        {
            if (grid.SelectedItem is Domain.Models.Profile p)
            {
                profiles.Activate(p.Id);
                grid.ItemsSource = profiles.GetAll();
                MessageBox.Show($"Profile '{p.Name}' activated.", "PICXYBLOX");
            }
        }));
        actions.Children.Add(Ui.SecondaryButton("📑 Duplicate", (_, _) =>
        {
            if (grid.SelectedItem is Domain.Models.Profile p)
            {
                profiles.Duplicate(p.Id);
                grid.ItemsSource = profiles.GetAll();
            }
        }));
        actions.Children.Add(Ui.SecondaryButton("🗑️ Delete", (_, _) =>
        {
            if (grid.SelectedItem is Domain.Models.Profile p)
            {
                var r = profiles.Delete(p.Id);
                MessageBox.Show(r.Message, "PICXYBLOX");
                grid.ItemsSource = profiles.GetAll();
            }
        }));
        panel.Children.Add(grid);
        panel.Children.Add(nameInput);
        panel.Children.Add(actions);
        ((StackPanel)listCard.Child).Children.Add(panel);
    }
}

// ================= PRESET MANAGER =================
public class PresetManagerPage : PageScaffold
{
    public PresetManagerPage() : base("📌", "Preset Manager", "Combines compatible settings into reusable session presets.")
    {
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();
        var card = Section("📌 Session Presets");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Muted("Presets bundle Roblox customization settings you can apply in one step."));

        foreach (var (name, desc) in new[]
        {
            ("Competitive", "Responsiveness-focused: high performance power plan, GPU preference, gaming mode."),
            ("Performance", "Maximum FPS: optimizations + reduced background load guidance."),
            ("Visual Quality", "Quality-first: keeps system defaults, disables optimizations."),
            ("Low-End System", "Lightweight: temp cleanup + conservative scaling.")
        })
        {
            var rowCard = Ui.InnerCard(new StackPanel());
            var row = (StackPanel)rowCard.Child!;
            row.Children.Add(new TextBlock { Text = name, FontFamily = Ui.Font, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Ui.Brush("#F4F4F0") });
            row.Children.Add(Ui.Muted(desc));
            row.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) });
            row.Children.Add(Ui.PrimaryButton("Apply preset", (_, _) =>
            {
                var roblox = settings.LoadRobloxSettings();
                roblox.ActiveExperienceProfile = name;
                if (name is "Competitive" or "Performance")
                {
                    roblox.PowerPlanPreference = "HighPerformance";
                    roblox.GamingModeEnabled = true;
                }
                else
                {
                    roblox.PowerPlanPreference = "Balanced";
                    roblox.GamingModeEnabled = false;
                }
                settings.SaveRobloxSettings(roblox);
                ServiceLocator.Get<Storage.ActivityLogRepository>().Add("Preset", "Apply", name);
                MessageBox.Show($"Preset '{name}' applied.", "PICXYBLOX");
            }));
            rowCard.Margin = new Thickness(0, 0, 0, 10);
            panel.Children.Add(rowCard);
        }
        ((StackPanel)card.Child).Children.Add(panel);
    }
}

// ================= CONFIGURATION MANAGER =================
public class ConfigurationManagerPage : PageScaffold
{
    public ConfigurationManagerPage() : base("📋", "Configuration Manager", "Validated management of Roblox ClientAppSettings.json — only verified keys you explicitly add. No invented keys.")
    {
        var config = ServiceLocator.Get<Customization.RobloxConfigService>();

        var infoCard = Section("ℹ️ Classification");
        var infoPanel = new StackPanel();
        infoPanel.Children.Add(Ui.CompatChip("CONDITIONAL"));
        infoPanel.Children.Add(Ui.Muted("ClientAppSettings.json is read by the Roblox client when present. Individual undocumented flags are NOT guaranteed functionality and may stop working after Roblox updates. PICXYBLOX writes only keys you add here, with automatic backup."));
        ((StackPanel)infoCard.Child).Children.Add(infoPanel);

        var keysCard = Section("🔑 Managed Keys");
        var keysPanel = new StackPanel();
        var keyInput = Ui.Input("Key name");
        var valueInput = Ui.Input("Value");
        keysPanel.Children.Add(keyInput);
        keysPanel.Children.Add(valueInput);
        var list = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        keysPanel.Children.Add(Ui.PrimaryButton("➕ Add / Update Key", (_, _) =>
        {
            var result = config.SetKey(keyInput.Text, valueInput.Text);
            MessageBox.Show(result.Message, "PICXYBLOX");
            RenderKeys(list, config);
        }));
        keysPanel.Children.Add(list);
        RenderKeys(list, config);
        ((StackPanel)keysCard.Child).Children.Add(keysPanel);

        var applyCard = Section("🚀 Apply to Roblox");
        var applyPanel = new StackPanel();
        applyPanel.Children.Add(Ui.Muted("Writes managed keys to ClientAppSettings.json in the active Roblox version folder. The previous file is backed up automatically."));
        applyPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) });
        applyPanel.Children.Add(Ui.PrimaryButton("Apply configuration", (_, _) =>
        {
            var result = config.ApplyToRoblox();
            MessageBox.Show(result.Message, "PICXYBLOX");
        }));
        ((StackPanel)applyCard.Child).Children.Add(applyPanel);
    }

    private static void RenderKeys(StackPanel target, Customization.RobloxConfigService config)
    {
        target.Children.Clear();
        foreach (var (key, value) in config.GetManagedKeys())
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            row.Children.Add(Ui.Muted($"{key} = {value}"));
            row.Children.Add(Ui.SecondaryButton("Remove", (_, _) =>
            {
                config.RemoveKey(key);
                RenderKeys(target, config);
            }));
            target.Children.Add(row);
        }
        if (config.GetManagedKeys().Count == 0) target.Children.Add(Ui.Muted("No managed keys."));
    }
}
