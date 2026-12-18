using System.Text.Json;
using K681Studio.Core.Device;

namespace K681Studio.App.Services;

public sealed class AppProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Profile";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.Now;

    public string? Page { get; set; }
    public string? Rgb { get; set; }
    public Dictionary<int, string> Matrices { get; set; } = new();
    public bool MatricesCaptured { get; set; }
    public List<MacroDefinition> Macros { get; set; } = new();
    public bool MacrosCaptured { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool RgbCaptured => !string.IsNullOrWhiteSpace(Rgb);

    [System.Text.Json.Serialization.JsonIgnore]
    public string Summary
    {
        get
        {
            var parts = new List<string> { "Lighting" };
            if (RgbCaptured) parts.Add("Per-key colors");
            if (MatricesCaptured) parts.Add("Keymap");
            if (MacrosCaptured) parts.Add("Macros");
            return string.Join(" · ", parts);
        }
    }
}

public sealed record ProfileApplyResult(
    bool Partial,
    string Message,
    bool Lighting,
    bool Keymap,
    bool Rgb,
    bool Macros);

/// <summary>App-level profiles stored in %LOCALAPPDATA%\K681Studio\profiles.</summary>
public sealed class ProfileService
{
    public static ProfileService Current { get; } = new();

    public event EventHandler? Changed;

    public List<AppProfile> Profiles { get; } = new();
    public string Root { get; }
    public AppProfile? ActiveProfile => Profiles.FirstOrDefault(p => p.Id == ActiveProfileId);
    public string? ActiveProfileId { get; private set; }

    private readonly AppSettings _settings = AppSettings.Load();

    private ProfileService()
    {
        Root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "K681Studio", "profiles");
        Directory.CreateDirectory(Root);
        Load();
        ActiveProfileId = _settings.ActiveProfileId;
    }

    public void Load()
    {
        Profiles.Clear();
        foreach (var file in Directory.EnumerateFiles(Root, "*.json").OrderBy(f => f))
        {
            try
            {
                var profile = JsonSerializer.Deserialize<AppProfile>(File.ReadAllText(file));
                if (profile is null || string.IsNullOrWhiteSpace(profile.Id)) continue;
                Profiles.Add(profile);
            }
            catch (Exception ex)
            {
                App.LogCrash("Profile load", ex);
            }
        }
        Profiles.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public async Task<AppProfile> CreateFromCurrentAsync(DeviceService device, string name)
    {
        if (device.Page is null)
            throw new InvalidOperationException("The device state is not loaded yet.");

        await device.RefreshAsync(loadRgb: true, loadMatrix: true, force: true);

        bool wired = device.IsDemo || device.Device?.Link.Kind == "wired";
        var profile = new AppProfile
        {
            Name = UniqueName(string.IsNullOrWhiteSpace(name) ? "New profile" : name.Trim()),
            Page = Convert.ToBase64String(device.Page.Raw),
        };

        if (device.Rgb is not null)
            profile.Rgb = Convert.ToBase64String(RgbPlanes.ToPlanes(device.Rgb));

        if (wired)
        {
            foreach (var (layer, data) in device.Matrices)
                profile.Matrices[layer] = Convert.ToBase64String(data);
            profile.MatricesCaptured = profile.Matrices.Count > 0;
            try
            {
                profile.Macros = await device.ReadMacrosAsync();
                profile.MacrosCaptured = true;
            }
            catch
            {
                profile.MacrosCaptured = false;
            }
        }

        Save(profile);
        SetActive(profile);
        return profile;
    }

    public async Task<ProfileApplyResult> ApplyAsync(AppProfile profile, DeviceService device)
    {
        if (device.Page is null && !device.IsDemo)
            throw new InvalidOperationException("The device is not connected.");

        if (device.IsDemo)
        {
            device.ApplyDemoProfile(profile);
            SetActive(profile);
            return new ProfileApplyResult(false, $"Applied {profile.Name}.", true,
                profile.MatricesCaptured, profile.RgbCaptured, profile.MacrosCaptured);
        }

        if (device.Device is null)
            throw new InvalidOperationException("The device is not connected.");

        bool wired = device.Device.Link.Kind == "wired";
        try { await device.BackupAsync(includeMacros: wired); } catch (Exception ex) { App.LogCrash("Profile backup", ex); }

        bool lighting = false, keymap = false, rgb = false, macros = false;

        if (!string.IsNullOrWhiteSpace(profile.Page))
        {
            var page = ConfigPage.From(Convert.FromBase64String(profile.Page));
            // Effects 6 (Rainbow_wheel), 14 (Retinue scanning) and 18 (Rotating
            // storm) are absent from the OEM effect list and leave the K681 PRO
            // dark. Fall back to a nearby supported effect for older profiles.
            if (!page.CustomFlag && page.Effect is 6 or 14 or 18)
                page.SetEffect(page.Effect == 6 ? 3 : page.Effect == 14 ? 13 : 17);
            await device.WritePageAsync(page);
            lighting = true;
        }

        if (profile.MatricesCaptured)
        {
            if (wired)
            {
                foreach (var (layer, encoded) in profile.Matrices.OrderBy(kv => kv.Key))
                    await device.WriteMatrixAsync(layer, Convert.FromBase64String(encoded));
                keymap = true;
            }
        }

        if (profile.RgbCaptured && !string.IsNullOrWhiteSpace(profile.Rgb))
        {
            if (wired)
            {
                var planes = Convert.FromBase64String(profile.Rgb);
                var colors = RgbPlanes.FromPlanes(planes, device.Profile.RgbSlots);
                await device.WriteRgbAsync(colors);
                rgb = true;
            }
        }

        if (profile.MacrosCaptured)
        {
            if (wired)
            {
                await device.SaveMacrosAsync(profile.Macros);
                macros = true;
            }
        }

        SetActive(profile);
        bool partial = (profile.MatricesCaptured && !keymap) ||
                       (profile.RgbCaptured && !rgb) ||
                       (profile.MacrosCaptured && !macros);
        string message = partial
            ? $"Applied {profile.Name} lighting. Keymap, per-key colors and macros need the USB cable."
            : $"Applied {profile.Name}.";
        return new ProfileApplyResult(partial, message, lighting, keymap, rgb, macros);
    }

    public void Rename(AppProfile profile, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        profile.Name = UniqueName(name.Trim(), profile.Id);
        profile.ModifiedAt = DateTimeOffset.Now;
        Save(profile);
        if (ActiveProfileId == profile.Id) SetActive(profile);
    }

    public void Delete(AppProfile profile)
    {
        try
        {
            var path = PathFor(profile.Id);
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex)
        {
            App.LogCrash("Profile delete", ex);
        }
        Profiles.RemoveAll(p => p.Id == profile.Id);
        if (ActiveProfileId == profile.Id)
        {
            ActiveProfileId = null;
            _settings.ActiveProfileId = null;
            _settings.Save();
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetActive(AppProfile? profile)
    {
        ActiveProfileId = profile?.Id;
        _settings.ActiveProfileId = profile?.Id;
        _settings.Save();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public async Task ExportAsync(AppProfile profile, string path)
    {
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(profile, JsonOptions));
    }

    public async Task<AppProfile> ImportAsync(string path)
    {
        var profile = JsonSerializer.Deserialize<AppProfile>(await File.ReadAllTextAsync(path), JsonOptions)
            ?? throw new InvalidOperationException("The selected file is not a K681 profile.");
        profile.Id = Guid.NewGuid().ToString("N");
        profile.Name = UniqueName(profile.Name);
        profile.CreatedAt = DateTimeOffset.Now;
        profile.ModifiedAt = DateTimeOffset.Now;
        Save(profile);
        return profile;
    }

    private void Save(AppProfile profile)
    {
        try
        {
            Directory.CreateDirectory(Root);
            File.WriteAllText(PathFor(profile.Id), JsonSerializer.Serialize(profile, JsonOptions));
        }
        catch (Exception ex)
        {
            App.LogCrash("Profile save", ex);
            throw;
        }

        var existing = Profiles.FindIndex(p => p.Id == profile.Id);
        if (existing >= 0) Profiles[existing] = profile;
        else Profiles.Add(profile);
        Profiles.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private string PathFor(string id) => Path.Combine(Root, id + ".json");

    private string UniqueName(string name, string? exceptId = null)
    {
        string candidate = name;
        int n = 2;
        while (Profiles.Any(p => p.Id != exceptId && string.Equals(p.Name, candidate, StringComparison.CurrentCultureIgnoreCase)))
            candidate = $"{name} {n++}";
        return candidate;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };
}
