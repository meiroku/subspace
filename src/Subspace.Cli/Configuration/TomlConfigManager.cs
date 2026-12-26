using Subspace.Cli.Models;

namespace Subspace.Cli.Configuration;

/// <summary>
/// TOML-based configuration manager following the Subspace spec.
/// Uses machine.toml, config.toml, policy.toml format.
/// </summary>
public class TomlConfigManager
{
    private static string GetConfigDir()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var dir = Path.Combine(home, ".config", "subspace");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string GetStoreDir()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var dir = Path.Combine(home, ".local", "share", "subspace");
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(Path.Combine(dir, "machines"));
        Directory.CreateDirectory(Path.Combine(dir, "images"));
        return dir;
    }

    public static string GetUserConfigPath() => Path.Combine(GetConfigDir(), "config.toml");
    public static string GetTrustedPath() => Path.Combine(GetConfigDir(), "trusted.toml");
    public static string GetPolicyPath() => Path.Combine(GetConfigDir(), "policy.toml");
    public static string GetStorePath() => GetStoreDir();
    public static string GetMachinesPath() => Path.Combine(GetStoreDir(), "machines");
    public static string GetImagesPath() => Path.Combine(GetStoreDir(), "images");

    public static TomlUserConfig LoadUserConfig()
    {
        var path = GetUserConfigPath();
        var config = new TomlUserConfig();
        if (!File.Exists(path))
            return config;

        try
        {
            var content = File.ReadAllText(path);
            var doc = SimpleTomlParser.Parse(content);

            if (doc.Root.TryGetValue("default_machine", out var dm))
                config.DefaultMachine = dm.ToString() ?? "";
            if (doc.Root.TryGetValue("default_profile", out var dp))
                config.DefaultProfile = dp.ToString() ?? "";
            if (doc.Root.TryGetValue("locale_policy", out var lp))
                config.LocalePolicy = lp.ToString() ?? "host";

            if (doc.Sections.TryGetValue("ui", out var ui))
            {
                if (ui.TryGetValue("color", out var color))
                    config.UiColor = color.ToString() ?? "auto";
                if (ui.TryGetValue("progress", out var progress))
                    config.UiProgress = progress.ToString() ?? "auto";
            }
        }
        catch
        {
            // Return defaults on parse error
        }

        return config;
    }

    public static void SaveUserConfig(TomlUserConfig config)
    {
        var doc = new SimpleTomlParser.TomlDocument();
        doc.Root["default_machine"] = config.DefaultMachine;
        doc.Root["default_profile"] = config.DefaultProfile;
        doc.Root["locale_policy"] = config.LocalePolicy;

        var uiSection = new Dictionary<string, object>
        {
            ["color"] = config.UiColor,
            ["progress"] = config.UiProgress
        };
        doc.Sections["ui"] = uiSection;

        var content = SimpleTomlParser.ToToml(doc);
        File.WriteAllText(GetUserConfigPath(), content);
    }

    public static HashSet<string> LoadTrustedDirs()
    {
        var path = GetTrustedPath();
        if (!File.Exists(path))
            return new HashSet<string>();

        try
        {
            var content = File.ReadAllText(path);
            var doc = SimpleTomlParser.Parse(content);
            var dirs = new HashSet<string>();

            if (doc.Root.TryGetValue("trusted", out var trusted) && trusted is List<object> list)
            {
                foreach (var item in list)
                {
                    dirs.Add(item.ToString() ?? "");
                }
            }
            return dirs;
        }
        catch
        {
            return new HashSet<string>();
        }
    }

    public static void SaveTrustedDirs(HashSet<string> dirs)
    {
        var doc = new SimpleTomlParser.TomlDocument();
        doc.Root["trusted"] = dirs.Cast<object>().ToList();
        var content = SimpleTomlParser.ToToml(doc);
        File.WriteAllText(GetTrustedPath(), content);
    }

    public static string GetMachineConfigPath(string machineName, int uid)
    {
        var machineDir = Path.Combine(GetMachinesPath(), $"u{uid}", machineName);
        Directory.CreateDirectory(machineDir);
        return Path.Combine(machineDir, "machine.toml");
    }

    public static MachineConfig? LoadMachineConfig(string machineName, int uid)
    {
        var path = GetMachineConfigPath(machineName, uid);
        if (!File.Exists(path))
        {
            // Try JSON fallback for backward compatibility (inline, no circular ref)
            var jsonPath = Path.Combine(Path.GetDirectoryName(path)!, "machine.json");
            if (File.Exists(jsonPath))
            {
                try
                {
                    var json = File.ReadAllText(jsonPath);
                    return System.Text.Json.JsonSerializer.Deserialize<MachineConfig>(json,
                        new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase });
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        try
        {
            var content = File.ReadAllText(path);
            var doc = SimpleTomlParser.Parse(content);
            var config = new MachineConfig();

            // Root level
            if (doc.Root.TryGetValue("schema", out var schema) && schema is int s)
                config.Schema = s;
            if (doc.Root.TryGetValue("name", out var name))
                config.Name = name.ToString() ?? "";
            if (doc.Root.TryGetValue("autostart", out var autostart))
                config.Autostart = autostart.ToString() == "login" ? AutostartMode.Login : AutostartMode.Never;

            // Owner section
            if (doc.Sections.TryGetValue("owner", out var owner))
            {
                if (owner.TryGetValue("uid", out var uidVal) && uidVal is int u)
                    config.Owner.Uid = u;
                if (owner.TryGetValue("gid", out var gidVal) && gidVal is int g)
                    config.Owner.Gid = g;
                if (owner.TryGetValue("user", out var userVal))
                    config.Owner.User = userVal.ToString() ?? "";
            }
            else if (doc.Root.TryGetValue("owner", out var ownerObj) && ownerObj is Dictionary<string, object> ownerDict)
            {
                if (ownerDict.TryGetValue("uid", out var uidVal) && uidVal is int u)
                    config.Owner.Uid = u;
                if (ownerDict.TryGetValue("gid", out var gidVal) && gidVal is int g)
                    config.Owner.Gid = g;
                if (ownerDict.TryGetValue("user", out var userVal))
                    config.Owner.User = userVal.ToString() ?? "";
            }

            // Profile
            if (doc.Root.TryGetValue("profile", out var profile))
                config.Profile = profile.ToString() == "isolated" ? MachineProfile.Isolated : MachineProfile.Integrated;

            // Image section
            if (doc.Sections.TryGetValue("image", out var image))
            {
                if (image.TryGetValue("name", out var imgName))
                    config.Image.Name = imgName.ToString() ?? "";
                if (image.TryGetValue("base", out var imgBase))
                    config.Image.Base = imgBase.ToString() ?? "";
            }

            // Network section
            if (doc.Sections.TryGetValue("network", out var network))
            {
                if (network.TryGetValue("mode", out var mode))
                    config.Network.Mode = mode.ToString() == "host" ? NetworkMode.Host : NetworkMode.Pasta;
                if (network.TryGetValue("expose", out var expose) && expose is List<object> exposeList)
                    config.Network.Expose = exposeList.Select(e => e.ToString() ?? "").ToList();
                if (network.TryGetValue("host_access", out var hostAccess) && hostAccess is List<object> haList)
                    config.Network.HostAccess = haList.Select(h => h.ToString() ?? "").ToList();
            }

            // Devices section
            if (doc.Sections.TryGetValue("devices", out var devices))
            {
                if (devices.TryGetValue("classes", out var classes) && classes is List<object> classList)
                {
                    config.Devices.Classes = classList.Select(c => ParseDeviceClass(c.ToString())).Where(c => c.HasValue).Select(c => c!.Value).ToList();
                }
                if (devices.TryGetValue("gpu_driver", out var gpuDriver))
                    config.Devices.GpuDriver = gpuDriver.ToString() == "host-cdi" ? GpuDriverMode.HostCdi :
                                               gpuDriver.ToString() == "guest" ? GpuDriverMode.Guest :
                                               GpuDriverMode.Auto;
            }

            // Resources section
            if (doc.Sections.TryGetValue("resources", out var resources))
            {
                if (resources.TryGetValue("memory_max", out var memMax)) config.Resources.MemoryMax = memMax.ToString() ?? "75%";
                if (resources.TryGetValue("memory_high", out var memHigh)) config.Resources.MemoryHigh = memHigh.ToString() ?? "90%";
                if (resources.TryGetValue("swap_max", out var swapMax)) config.Resources.SwapMax = swapMax.ToString() ?? "0";
                if (resources.TryGetValue("cpus", out var cpus)) config.Resources.Cpus = cpus.ToString() ?? "all";
                if (resources.TryGetValue("cpu_weight", out var cpuWeight) && cpuWeight is int cw) config.Resources.CpuWeight = cw;
                if (resources.TryGetValue("tasks_max", out var tasksMax) && tasksMax is int tm) config.Resources.TasksMax = tm;
                if (resources.TryGetValue("shm_size", out var shmSize)) config.Resources.ShmSize = shmSize.ToString() ?? "auto";
                if (resources.TryGetValue("disk_max", out var diskMax)) config.Resources.DiskMax = diskMax.ToString() ?? "none";
                if (resources.TryGetValue("rtprio", out var rtprio) && rtprio is int rp) config.Resources.Rtprio = rp;
            }

            // Integration section
            if (doc.Sections.TryGetValue("integration", out var integration))
            {
                if (integration.TryGetValue("wayland", out var wayland))
                    config.Integration.Wayland = wayland.ToString() == "direct" ? WaylandMode.Direct :
                                                  wayland.ToString() == "off" ? WaylandMode.Off :
                                                  WaylandMode.SecurityContext;
                if (integration.TryGetValue("x11", out var x11) && x11 is bool x11Bool)
                    config.Integration.X11 = x11Bool;
                if (integration.TryGetValue("audio", out var audio))
                    config.Integration.Audio = audio.ToString() == "full" ? AudioMode.Full :
                                                audio.ToString() == "off" ? AudioMode.Off :
                                                AudioMode.Playback;
                if (integration.TryGetValue("portal", out var portal) && portal is bool portalBool)
                    config.Integration.Portal = portalBool;
                if (integration.TryGetValue("export_apps", out var exportApps) && exportApps is bool eaBool)
                    config.Integration.ExportApps = eaBool;
                if (integration.TryGetValue("ssh_agent", out var sshAgent) && sshAgent is bool saBool)
                    config.Integration.SshAgent = saBool;
                if (integration.TryGetValue("git_credential", out var gitCred) && gitCred is List<object> gcList)
                    config.Integration.GitCredential = gcList.Select(g => g.ToString() ?? "").ToList();
                if (integration.TryGetValue("ime", out var ime))
                    config.Integration.Ime = ime.ToString() == "fcitx5" ? ImeMode.Fcitx5 :
                                              ime.ToString() == "ibus" ? ImeMode.Ibus :
                                              ime.ToString() == "off" ? ImeMode.Off :
                                              ImeMode.Wayland;
                if (integration.TryGetValue("url_schemes", out var urlSchemes) && urlSchemes is List<object> usList)
                    config.Integration.UrlSchemes = usList.Select(u => u.ToString() ?? "").ToList();
            }

            // Bind array
            if (doc.ArraySections.TryGetValue("bind", out var binds))
            {
                config.Bind = binds.Select(b => new BindEntry
                {
                    Src = b.TryGetValue("src", out var src) ? src.ToString() ?? "" : "",
                    Dst = b.TryGetValue("dst", out var dst) ? dst.ToString() ?? "" : "",
                    Ro = b.TryGetValue("ro", out var ro) && ro is bool roBool ? roBool : false
                }).ToList();
            }

            return config;
        }
        catch
        {
            return null;
        }
    }

    public static void SaveMachineConfig(MachineConfig config, int uid)
    {
        var doc = new SimpleTomlParser.TomlDocument();

        doc.Root["schema"] = config.Schema;
        doc.Root["name"] = config.Name;
        doc.Root["profile"] = config.Profile == MachineProfile.Isolated ? "isolated" : "integrated";
        doc.Root["autostart"] = config.Autostart == AutostartMode.Login ? "login" : "never";

        // Owner as inline table
        doc.Root["owner"] = new Dictionary<string, object>
        {
            ["uid"] = config.Owner.Uid,
            ["gid"] = config.Owner.Gid,
            ["user"] = config.Owner.User
        };

        // Image section
        doc.Sections["image"] = new Dictionary<string, object>
        {
            ["name"] = config.Image.Name,
            ["base"] = config.Image.Base
        };

        // Network section
        doc.Sections["network"] = new Dictionary<string, object>
        {
            ["mode"] = config.Network.Mode == NetworkMode.Host ? "host" : "pasta",
            ["expose"] = config.Network.Expose.Cast<object>().ToList(),
            ["host_access"] = config.Network.HostAccess.Cast<object>().ToList()
        };

        // Devices section
        doc.Sections["devices"] = new Dictionary<string, object>
        {
            ["classes"] = config.Devices.Classes.Select(c => (object)c.ToString().ToLower()).ToList(),
            ["gpu_driver"] = config.Devices.GpuDriver switch
            {
                GpuDriverMode.HostCdi => "host-cdi",
                GpuDriverMode.Guest => "guest",
                _ => "auto"
            }
        };

        // Resources section
        doc.Sections["resources"] = new Dictionary<string, object>
        {
            ["memory_max"] = config.Resources.MemoryMax,
            ["memory_high"] = config.Resources.MemoryHigh,
            ["swap_max"] = config.Resources.SwapMax,
            ["cpus"] = config.Resources.Cpus,
            ["cpu_weight"] = config.Resources.CpuWeight,
            ["tasks_max"] = config.Resources.TasksMax,
            ["shm_size"] = config.Resources.ShmSize,
            ["disk_max"] = config.Resources.DiskMax,
            ["rtprio"] = config.Resources.Rtprio
        };

        // Integration section
        doc.Sections["integration"] = new Dictionary<string, object>
        {
            ["wayland"] = config.Integration.Wayland switch
            {
                WaylandMode.Direct => "direct",
                WaylandMode.Off => "off",
                _ => "security-context"
            },
            ["x11"] = config.Integration.X11,
            ["audio"] = config.Integration.Audio switch
            {
                AudioMode.Full => "full",
                AudioMode.Off => "off",
                _ => "playback"
            },
            ["portal"] = config.Integration.Portal,
            ["export_apps"] = config.Integration.ExportApps,
            ["ssh_agent"] = config.Integration.SshAgent,
            ["git_credential"] = config.Integration.GitCredential.Cast<object>().ToList(),
            ["ime"] = config.Integration.Ime switch
            {
                ImeMode.Fcitx5 => "fcitx5",
                ImeMode.Ibus => "ibus",
                ImeMode.Off => "off",
                _ => "wayland"
            },
            ["url_schemes"] = config.Integration.UrlSchemes.Cast<object>().ToList()
        };

        // Bind array
        if (config.Bind.Count > 0)
        {
            doc.ArraySections["bind"] = config.Bind.Select(b => new Dictionary<string, object>
            {
                ["src"] = b.Src,
                ["dst"] = b.Dst,
                ["ro"] = b.Ro
            }).ToList();
        }

        var content = SimpleTomlParser.ToToml(doc);
        var path = GetMachineConfigPath(config.Name, uid);
        File.WriteAllText(path, content);
    }

    public static List<string> GetMachineNames(int uid)
    {
        var machinesDir = Path.Combine(GetMachinesPath(), $"u{uid}");
        if (!Directory.Exists(machinesDir))
            return new List<string>();

        return Directory.GetDirectories(machinesDir)
            .Select(Path.GetFileName)
            .Where(n => n != null && !n.StartsWith("."))
            .Cast<string>()
            .ToList();
    }

    private static DeviceClass? ParseDeviceClass(string? name)
    {
        return name?.ToLower() switch
        {
            "gpu" => DeviceClass.Gpu,
            "fuse" => DeviceClass.Fuse,
            "kvm" => DeviceClass.Kvm,
            "input" => DeviceClass.Input,
            "uinput" => DeviceClass.Uinput,
            "usb" => DeviceClass.Usb,
            _ => null
        };
    }
}

public class TomlUserConfig
{
    public string DefaultMachine { get; set; } = "";
    public string DefaultProfile { get; set; } = "";
    public string LocalePolicy { get; set; } = "host";
    public string UiColor { get; set; } = "auto";
    public string UiProgress { get; set; } = "auto";
}
