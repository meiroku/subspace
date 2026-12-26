using Subspace.Cli.Configuration;
using Subspace.Cli.Models;

namespace Subspace.Cli.Commands;

public class RestartCommand : Command
{
    public override string Name => "restart";
    public override string Description => "Restart a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace restart <machine>... | --all");
            return (int)ExitCode.InvalidArguments;
        }

        var uid = ConfigManager.GetCurrentUid();
        var machineNames = args.Contains("--all")
            ? ConfigManager.GetMachineNames(uid)
            : args.Where(a => !a.StartsWith("-")).ToList();

        foreach (var name in machineNames)
        {
            var config = ConfigManager.LoadMachineConfig(name, uid);
            if (config == null)
            {
                WriteError($"Machine '{name}' not found.");
                continue;
            }

            var currentState = Configuration.StateManager.GetState(name, uid);
            Console.WriteLine($"Restarting machine '{name}'...");

            // Simulate restart: stop then start
            if (currentState == MachineState.Running)
            {
                Configuration.StateManager.SetState(name, uid, MachineState.Stopping);
                System.Threading.Thread.Sleep(50);
            }
            Configuration.StateManager.SetState(name, uid, MachineState.Starting);
            System.Threading.Thread.Sleep(50);
            Configuration.StateManager.SetState(name, uid, MachineState.Running);
            Configuration.StateManager.SetLastStartedAt(name, uid, DateTime.Now);

            Console.WriteLine($"  State: running");
            Console.WriteLine("Note: Actual restart requires Linux with systemd-nspawn.");
            Console.WriteLine("This is a mock on Windows.");
        }

        return await Task.FromResult(0);
    }
}

public class ImageCommand : Command
{
    public override string Name => "image";
    public override string Description => "Manage images";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace image <ls|pull|provision|load|rm|prune> ...");
            return (int)ExitCode.InvalidArguments;
        }

        var subcommand = args[0];
        var subArgs = args.Skip(1).ToArray();

        switch (subcommand)
        {
            case "ls":
                return await ListImagesAsync(subArgs);
            case "pull":
                return await PullImageAsync(subArgs);
            case "provision":
                return await ProvisionImageAsync(subArgs);
            case "load":
                return await LoadImageAsync(subArgs);
            case "rm":
                return await RemoveImageAsync(subArgs);
            case "prune":
                return await PruneImagesAsync(subArgs);
            default:
                WriteError($"Unknown image subcommand: {subcommand}");
                return (int)ExitCode.InvalidArguments;
        }
    }

    private Task<int> ListImagesAsync(string[] args)
    {
        var json = args.Contains("--json");
        var imagesPath = ConfigManager.GetImagesPath();

        if (!Directory.Exists(imagesPath))
        {
            Console.WriteLine("No images found.");
            return Task.FromResult(0);
        }

        var images = Directory.GetDirectories(imagesPath)
            .Select(d => new
            {
                name = Path.GetFileName(d),
                isUpstream = Path.GetFileName(d).StartsWith("upstream-"),
                size = GetDirectorySize(d)
            })
            .ToList();

        if (json)
        {
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(images, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            return Task.FromResult(0);
        }

        if (images.Count == 0)
        {
            Console.WriteLine("No images found.");
            Console.WriteLine("Pull one with: subspace image pull <ref>");
            return Task.FromResult(0);
        }

        Console.WriteLine($"{"NAME",-40} {"TYPE",-12} {"SIZE"}");
        Console.WriteLine(new string('-', 70));
        foreach (var img in images)
        {
            var type = img.isUpstream ? "upstream" : "base";
            Console.WriteLine($"{img.name,-40} {type,-12} {FormatSize(img.size)}");
        }

        return Task.FromResult(0);
    }

    private Task<int> PullImageAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace image pull <ref> [--download-only] [--refresh]");
            return Task.FromResult((int)ExitCode.InvalidArguments);
        }

        var reference = args[0];
        var downloadOnly = args.Contains("--download-only");
        var refresh = args.Contains("--refresh");

        Console.WriteLine($"Pulling image '{reference}'...");
        Console.WriteLine("  [1/3] Fetching manifest...");
        Console.WriteLine("  [2/3] Downloading layers...");
        Console.WriteLine("  [3/3] Verifying digests...");
        Console.WriteLine();
        Console.WriteLine("Note: Actual OCI image pulling requires network access and Linux.");
        Console.WriteLine("This is a mock on Windows.");

        // Create a mock image entry
        var imagesPath = ConfigManager.GetImagesPath();
        Directory.CreateDirectory(imagesPath);
        var imageName = reference.Replace(":", "-").Replace("/", "-");
        var imageDir = Path.Combine(imagesPath, $"upstream-{imageName}-abc123");
        Directory.CreateDirectory(imageDir);
        File.WriteAllText(Path.Combine(imageDir, "image.json"), $"{{\"reference\":\"{reference}\",\"digest\":\"sha256:abc123...\"}}");

        Console.WriteLine($"Image '{reference}' pulled successfully (mock).");
        return Task.FromResult(0);
    }

    private Task<int> ProvisionImageAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace image provision <alias>");
            return Task.FromResult((int)ExitCode.InvalidArguments);
        }

        var alias = args[0];
        Console.WriteLine($"Provisioning image '{alias}'...");
        Console.WriteLine("  Installing systemd...");
        Console.WriteLine("  Installing dbus...");
        Console.WriteLine("  Installing Xwayland...");
        Console.WriteLine("  Installing Mesa/Vulkan...");
        Console.WriteLine("  Installing pipewire-pulse...");
        Console.WriteLine();
        Console.WriteLine("Note: Actual provisioning requires Linux with nspawn.");
        Console.WriteLine("This is a mock on Windows.");
        return Task.FromResult(0);
    }

    private Task<int> LoadImageAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace image load <name> <rootfs>");
            return Task.FromResult((int)ExitCode.InvalidArguments);
        }

        var name = args[0];
        var rootfs = args[1];
        Console.WriteLine($"Loading image '{name}' from '{rootfs}'...");
        Console.WriteLine("Note: Actual image loading requires Linux.");
        Console.WriteLine("This is a mock on Windows.");
        return Task.FromResult(0);
    }

    private Task<int> RemoveImageAsync(string[] args)
    {
        var dryRun = args.Contains("--dry-run");
        var yes = args.Contains("-y") || args.Contains("--yes");
        var names = args.Where(a => !a.StartsWith("-")).ToList();

        if (names.Count == 0)
        {
            WriteError("Usage: subspace image rm [--dry-run] [-y] <name>...");
            return Task.FromResult((int)ExitCode.InvalidArguments);
        }

        foreach (var name in names)
        {
            if (dryRun)
            {
                Console.WriteLine($"[DRY RUN] Would remove image '{name}'");
                continue;
            }
            Console.WriteLine($"Removing image '{name}'... (mock)");
        }
        return Task.FromResult(0);
    }

    private Task<int> PruneImagesAsync(string[] args)
    {
        var dryRun = args.Contains("--dry-run");
        if (dryRun)
        {
            Console.WriteLine("[DRY RUN] Would prune unused images");
        }
        else
        {
            Console.WriteLine("Pruning unused images... (mock)");
        }
        return Task.FromResult(0);
    }

    private static long GetDirectorySize(string path)
    {
        try
        {
            return Directory.GetFiles(path, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
        }
        catch
        {
            return 0;
        }
    }

    private static string FormatSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}

public class BindCommand : Command
{
    public override string Name => "bind";
    public override string Description => "Bind a host path into a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        var nonOptionArgs = args.Where(a => !a.StartsWith("-")).ToList();
        if (nonOptionArgs.Count < 2)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace bind <machine> <src> [--as <dst>] [--ro] [--once]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineName = nonOptionArgs[0];
        var src = nonOptionArgs[1];
        var ro = args.Contains("--ro");
        var once = args.Contains("--once");
        string? dst = null;

        var asIndex = Array.IndexOf(args, "--as");
        if (asIndex >= 0 && asIndex + 1 < args.Length)
            dst = args[asIndex + 1];

        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        if (!Directory.Exists(src) && !File.Exists(src))
        {
            OutputHelper.WriteError("E_PATH_NOT_FOUND", $"Source path '{src}' does not exist.", json: json);
            return ExitCodes.NotFound;
        }

        dst ??= src;

        // Check if already bound
        if (config.Bind.Any(b => b.Src == src))
        {
            OutputHelper.WriteError("E_ALREADY_BOUND", $"Path '{src}' is already bound.", json: json);
            return ExitCodes.InvalidArguments;
        }

        // Check for hidden paths (dot files) per spec
        var pathFileName = Path.GetFileName(src);
        if (pathFileName.StartsWith(".") && !once)
        {
            OutputHelper.WriteError("E_HIDDEN_PATH", $"Path '{src}' is a hidden path (starts with '.').",
                cause: "Hidden paths may contain credentials or configuration.",
                remedy: "Use 'subspace bind --once' for runtime-only, or ask admin to add to policy allow_hidden.",
                json: json);
            return ExitCodes.AuthorizationRequired;
        }

        if (!once)
        {
            config.Bind.Add(new BindEntry
            {
                Src = src,
                Dst = dst,
                Ro = ro
            });
            ConfigManager.SaveMachineConfig(config, uid);
        }

        if (json)
        {
            OutputHelper.WriteJson(new
            {
                schema = 1,
                ok = true,
                machine = machineName,
                bind = new { src, dst, ro, scope = once ? "once" : "always" }
            });
        }
        else if (!quiet)
        {
            Console.WriteLine($"Bound '{src}' -> '{dst}' in machine '{machineName}'");
            Console.WriteLine($"  Mode: {(ro ? "read-only" : "read-write")}");
            Console.WriteLine($"  Scope: {(once ? "once (runtime only)" : "always (persistent)")}");
            Console.WriteLine();
            Console.WriteLine("Note: Actual bind mount requires Linux.");
            Console.WriteLine("This is a mock on Windows.");
        }

        return ExitCodes.Success;
    }
}

public class UnbindCommand : Command
{
    public override string Name => "unbind";
    public override string Description => "Remove a bind from a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        var nonOptionArgs = args.Where(a => !a.StartsWith("-")).ToList();
        if (nonOptionArgs.Count < 2)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace unbind <machine> <dst>",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineName = nonOptionArgs[0];
        var dst = nonOptionArgs[1];

        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        var bind = config.Bind.FirstOrDefault(b => b.Dst == dst);
        if (bind == null)
        {
            OutputHelper.WriteError("E_BIND_NOT_FOUND", $"Bind '{dst}' not found in machine '{machineName}'.", json: json);
            return ExitCodes.NotFound;
        }

        config.Bind.Remove(bind);
        ConfigManager.SaveMachineConfig(config, uid);

        if (json)
        {
            OutputHelper.WriteJson(new
            {
                schema = 1,
                ok = true,
                machine = machineName,
                unbound = dst
            });
        }
        else if (!quiet)
        {
            Console.WriteLine($"Unbound '{dst}' from machine '{machineName}'.");
        }

        return ExitCodes.Success;
    }
}

public class DeviceCommand : Command
{
    public override string Name => "device";
    public override string Description => "Manage device classes";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        if (args.Length == 0)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace device <add|rm|ls> <machine> [<class>]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var subcommand = args[0];
        var nonOptionArgs = args.Skip(1).Where(a => !a.StartsWith("-")).ToList();
        if (nonOptionArgs.Count == 0)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", $"Usage: subspace device {subcommand} <machine> [<class>]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineName = nonOptionArgs[0];
        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        switch (subcommand)
        {
            case "ls":
                if (json)
                {
                    OutputHelper.WriteJson(new
                    {
                        schema = 1,
                        machine = machineName,
                        classes = config.Devices.Classes.Select(c => c.ToString().ToLower()).ToList()
                    });
                }
                else
                {
                    Console.WriteLine($"Device classes for '{machineName}':");
                    if (config.Devices.Classes.Count == 0)
                    {
                        Console.WriteLine("  (none)");
                    }
                    else
                    {
                        foreach (var cls in config.Devices.Classes)
                        {
                            Console.WriteLine($"  {cls.ToString().ToLower()}");
                        }
                    }
                }
                return ExitCodes.Success;

            case "add":
                if (nonOptionArgs.Count < 2)
                {
                    OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace device add <machine> <class>",
                        json: json);
                    return ExitCodes.InvalidArguments;
                }
                var addClassName = nonOptionArgs[1];
                var addClass = ParseDeviceClass(addClassName);
                if (!addClass.HasValue)
                {
                    OutputHelper.WriteError("E_UNKNOWN_CLASS", $"Unknown device class: {addClassName}",
                        remedy: "Valid classes: gpu, fuse, kvm, input, uinput, usb", json: json);
                    return ExitCodes.InvalidArguments;
                }

                // Check profile restrictions per spec §6.5
                if (config.Profile == MachineProfile.Isolated &&
                    (addClass.Value == DeviceClass.Input || addClass.Value == DeviceClass.Uinput || addClass.Value == DeviceClass.Usb))
                {
                    OutputHelper.WriteError("E_PROFILE_RESTRICTION",
                        $"Device class '{addClassName}' is not allowed for 'isolated' profile.",
                        cause: "isolated profile only allows gpu and fuse.",
                        json: json);
                    return ExitCodes.AuthorizationRequired;
                }

                if (config.Devices.Classes.Contains(addClass.Value))
                {
                    OutputHelper.WriteError("E_ALREADY_ADDED", $"Device class '{addClassName}' is already added.", json: json);
                    return ExitCodes.InvalidArguments;
                }

                config.Devices.Classes.Add(addClass.Value);
                ConfigManager.SaveMachineConfig(config, uid);

                if (json)
                {
                    OutputHelper.WriteJson(new
                    {
                        schema = 1,
                        ok = true,
                        machine = machineName,
                        added = addClassName.ToLower(),
                        classes = config.Devices.Classes.Select(c => c.ToString().ToLower()).ToList()
                    });
                }
                else if (!quiet)
                {
                    Console.WriteLine($"Added device class '{addClassName}' to '{machineName}'.");
                }
                return ExitCodes.Success;

            case "rm":
                if (nonOptionArgs.Count < 2)
                {
                    OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace device rm <machine> <class>",
                        json: json);
                    return ExitCodes.InvalidArguments;
                }
                var rmClassName = nonOptionArgs[1];
                var rmClass = ParseDeviceClass(rmClassName);
                if (!rmClass.HasValue)
                {
                    OutputHelper.WriteError("E_UNKNOWN_CLASS", $"Unknown device class: {rmClassName}", json: json);
                    return ExitCodes.InvalidArguments;
                }
                if (!config.Devices.Classes.Contains(rmClass.Value))
                {
                    OutputHelper.WriteError("E_NOT_ADDED", $"Device class '{rmClassName}' is not added.", json: json);
                    return ExitCodes.NotFound;
                }
                config.Devices.Classes.Remove(rmClass.Value);
                ConfigManager.SaveMachineConfig(config, uid);

                if (json)
                {
                    OutputHelper.WriteJson(new
                    {
                        schema = 1,
                        ok = true,
                        machine = machineName,
                        removed = rmClassName.ToLower(),
                        classes = config.Devices.Classes.Select(c => c.ToString().ToLower()).ToList()
                    });
                }
                else if (!quiet)
                {
                    Console.WriteLine($"Removed device class '{rmClassName}' from '{machineName}'.");
                }
                return ExitCodes.Success;

            default:
                OutputHelper.WriteError("E_UNKNOWN_SUBCOMMAND", $"Unknown device subcommand: {subcommand}",
                    remedy: "Usage: subspace device <add|rm|ls> <machine> [<class>]", json: json);
                return ExitCodes.InvalidArguments;
        }
    }

    private static DeviceClass? ParseDeviceClass(string name)
    {
        return name.ToLower() switch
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

public class ConfigCommand : Command
{
    public override string Name => "config";
    public override string Description => "Get or set configuration";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");
        var dryRun = args.Contains("--dry-run");

        if (args.Length == 0)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace config <get|set|unset> <key> [<value>] [-m <machine>] [--all] [--dry-run]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var subcommand = args[0];
        var subArgs = args.Skip(1).ToArray();

        string? machineName = null;
        for (int i = 0; i < subArgs.Length; i++)
        {
            if (subArgs[i] == "-m" && i + 1 < subArgs.Length)
            {
                machineName = subArgs[i + 1];
            }
        }

        if (machineName == null)
        {
            // User config
            return await ConfigUserAsync(subcommand, subArgs, json, quiet, dryRun);
        }
        else
        {
            // Machine config
            return await ConfigMachineAsync(subcommand, subArgs, machineName, json, quiet, dryRun);
        }
    }

    private Task<int> ConfigUserAsync(string subcommand, string[] args, bool json, bool quiet, bool dryRun)
    {
        var userConfig = ConfigManager.LoadUserConfig();

        switch (subcommand)
        {
            case "get":
                if (args.Length == 0 || args[0] == "--all")
                {
                    if (json)
                    {
                        OutputHelper.WriteJson(new
                        {
                            schema = 1,
                            config = new
                            {
                                default_machine = userConfig.DefaultMachine,
                                default_profile = userConfig.DefaultProfile,
                                locale_policy = userConfig.LocalePolicy,
                                ui = new { color = userConfig.Ui.Color, progress = userConfig.Ui.Progress }
                            }
                        });
                    }
                    else
                    {
                        Console.WriteLine("User configuration:");
                        Console.WriteLine($"  default_machine = {userConfig.DefaultMachine}");
                        Console.WriteLine($"  default_profile = {userConfig.DefaultProfile}");
                        Console.WriteLine($"  locale_policy = {userConfig.LocalePolicy}");
                        Console.WriteLine($"  ui.color = {userConfig.Ui.Color}");
                        Console.WriteLine($"  ui.progress = {userConfig.Ui.Progress}");
                    }
                }
                else
                {
                    var key = args[0];
                    var value = key switch
                    {
                        "default_machine" => userConfig.DefaultMachine,
                        "default_profile" => userConfig.DefaultProfile,
                        "locale_policy" => userConfig.LocalePolicy,
                        "ui.color" => userConfig.Ui.Color,
                        "ui.progress" => userConfig.Ui.Progress,
                        _ => null
                    };
                    if (value == null)
                    {
                        OutputHelper.WriteError("E_UNKNOWN_KEY", $"Unknown config key: {key}", json: json);
                        return Task.FromResult(ExitCodes.InvalidArguments);
                    }
                    if (json)
                    {
                        OutputHelper.WriteJson(new { schema = 1, key, value });
                    }
                    else
                    {
                        Console.WriteLine($"{key} = {value}");
                    }
                }
                return Task.FromResult(ExitCodes.Success);

            case "set":
                if (args.Length < 2)
                {
                    OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace config set <key> <value>", json: json);
                    return Task.FromResult(ExitCodes.InvalidArguments);
                }
                var setKey = args[0];
                var setValue = args[1];
                if (dryRun)
                {
                    if (json)
                    {
                        OutputHelper.WriteJson(new { schema = 1, dry_run = true, action = "set", key = setKey, value = setValue });
                    }
                    else
                    {
                        Console.WriteLine($"[DRY RUN] Would set {setKey} = {setValue}");
                    }
                    return Task.FromResult(ExitCodes.Success);
                }
                switch (setKey)
                {
                    case "default_machine": userConfig.DefaultMachine = setValue; break;
                    case "default_profile": userConfig.DefaultProfile = setValue; break;
                    case "locale_policy": userConfig.LocalePolicy = setValue; break;
                    case "ui.color": userConfig.Ui.Color = setValue; break;
                    case "ui.progress": userConfig.Ui.Progress = setValue; break;
                    default:
                        OutputHelper.WriteError("E_UNKNOWN_KEY", $"Unknown config key: {setKey}", json: json);
                        return Task.FromResult(ExitCodes.InvalidArguments);
                }
                ConfigManager.SaveUserConfig(userConfig);
                if (json)
                {
                    OutputHelper.WriteJson(new { schema = 1, ok = true, key = setKey, value = setValue });
                }
                else if (!quiet)
                {
                    Console.WriteLine($"Set {setKey} = {setValue}");
                }
                return Task.FromResult(ExitCodes.Success);

            case "unset":
                if (args.Length < 1)
                {
                    OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace config unset <key>", json: json);
                    return Task.FromResult(ExitCodes.InvalidArguments);
                }
                var unsetKey = args[0];
                switch (unsetKey)
                {
                    case "default_machine": userConfig.DefaultMachine = ""; break;
                    case "default_profile": userConfig.DefaultProfile = ""; break;
                    case "locale_policy": userConfig.LocalePolicy = "host"; break;
                    case "ui.color": userConfig.Ui.Color = "auto"; break;
                    case "ui.progress": userConfig.Ui.Progress = "auto"; break;
                    default:
                        OutputHelper.WriteError("E_UNKNOWN_KEY", $"Unknown config key: {unsetKey}", json: json);
                        return Task.FromResult(ExitCodes.InvalidArguments);
                }
                ConfigManager.SaveUserConfig(userConfig);
                if (json)
                {
                    OutputHelper.WriteJson(new { schema = 1, ok = true, unset = unsetKey });
                }
                else if (!quiet)
                {
                    Console.WriteLine($"Unset {unsetKey}");
                }
                return Task.FromResult(ExitCodes.Success);

            default:
                OutputHelper.WriteError("E_UNKNOWN_SUBCOMMAND", $"Unknown config subcommand: {subcommand}", json: json);
                return Task.FromResult(ExitCodes.InvalidArguments);
        }
    }

    private Task<int> ConfigMachineAsync(string subcommand, string[] args, string machineName, bool json, bool quiet, bool dryRun)
    {
        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return Task.FromResult(ExitCodes.NotFound);
        }

        switch (subcommand)
        {
            case "get":
                if (args.Length == 0 || args[0] == "--all")
                {
                    if (json)
                    {
                        OutputHelper.WriteJson(new
                        {
                            schema = 1,
                            machine = machineName,
                            config = new
                            {
                                profile = config.Profile.ToString().ToLower(),
                                autostart = config.Autostart.ToString().ToLower(),
                                network = new { mode = config.Network.Mode.ToString().ToLower() },
                                devices = new { classes = config.Devices.Classes.Select(c => c.ToString().ToLower()).ToList() },
                                resources = new
                                {
                                    memory_max = config.Resources.MemoryMax,
                                    cpus = config.Resources.Cpus
                                },
                                integration = new
                                {
                                    wayland = config.Integration.Wayland.ToString().ToLower(),
                                    audio = config.Integration.Audio.ToString().ToLower()
                                }
                            }
                        });
                    }
                    else
                    {
                        Console.WriteLine($"Machine '{machineName}' configuration:");
                        Console.WriteLine($"  profile = {config.Profile.ToString().ToLower()}");
                        Console.WriteLine($"  autostart = {config.Autostart.ToString().ToLower()}");
                        Console.WriteLine($"  network.mode = {config.Network.Mode.ToString().ToLower()}");
                        Console.WriteLine($"  devices.classes = [{string.Join(", ", config.Devices.Classes.Select(c => c.ToString().ToLower()))}]");
                        Console.WriteLine($"  resources.memory_max = {config.Resources.MemoryMax}");
                        Console.WriteLine($"  resources.cpus = {config.Resources.Cpus}");
                        Console.WriteLine($"  integration.wayland = {config.Integration.Wayland.ToString().ToLower()}");
                        Console.WriteLine($"  integration.audio = {config.Integration.Audio.ToString().ToLower()}");
                    }
                }
                else
                {
                    var key = args[0];
                    if (json)
                    {
                        OutputHelper.WriteJson(new { schema = 1, machine = machineName, key, note = "see --all for full list" });
                    }
                    else
                    {
                        Console.WriteLine($"  {key} = (see --all for full list)");
                    }
                }
                return Task.FromResult(ExitCodes.Success);

            case "set":
                OutputHelper.WriteError("E_USE_SPECIFIC_COMMAND",
                    "config set for machine: use specific commands like 'device add', 'bind', etc.",
                    json: json);
                return Task.FromResult(ExitCodes.InvalidArguments);

            default:
                OutputHelper.WriteError("E_UNKNOWN_SUBCOMMAND", $"Unknown config subcommand: {subcommand}", json: json);
                return Task.FromResult(ExitCodes.InvalidArguments);
        }
    }
}

public class CloneCommand : Command
{
    public override string Name => "clone";
    public override string Description => "Clone a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var dryRun = args.Contains("--dry-run");
        var yes = args.Contains("-y") || args.Contains("--yes");
        var quiet = args.Contains("-q");

        var nonOptionArgs = args.Where(a => !a.StartsWith("-")).ToList();
        if (nonOptionArgs.Count < 2)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace clone <src> <dst> [--from <snap>] [--profile integrated|isolated] [--dry-run] [-y]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var src = nonOptionArgs[0];
        var dst = nonOptionArgs[1];
        string? profile = null;
        string? fromSnap = null;

        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--profile" && i + 1 < args.Length)
            {
                profile = args[i + 1];
                i++;
            }
            else if (args[i] == "--from" && i + 1 < args.Length)
            {
                fromSnap = args[i + 1];
                i++;
            }
        }

        // Validate destination name
        if (!MachineResolver.IsValidMachineName(dst))
        {
            OutputHelper.WriteError("E_INVALID_NAME", $"Invalid machine name '{dst}'. Must match [a-z][a-z0-9-]{{0,31}}.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        if (MachineResolver.IsReservedWord(dst))
        {
            OutputHelper.WriteError("E_RESERVED_NAME", $"Machine name '{dst}' is a reserved word.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var uid = ConfigManager.GetCurrentUid();
        var srcConfig = ConfigManager.LoadMachineConfig(src, uid);
        if (srcConfig == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Source machine '{src}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        var existingNames = ConfigManager.GetMachineNames(uid);
        if (existingNames.Contains(dst))
        {
            OutputHelper.WriteError("E_MACHINE_EXISTS", $"Machine '{dst}' already exists.", json: json);
            return ExitCodes.InvalidArguments;
        }

        var targetProfile = profile == "isolated" ? MachineProfile.Isolated :
                            profile == "integrated" ? MachineProfile.Integrated :
                            srcConfig.Profile;

        if (dryRun)
        {
            if (json)
            {
                OutputHelper.WriteJson(new
                {
                    schema = 1,
                    dry_run = true,
                    action = "clone",
                    source = src,
                    destination = new { name = dst, profile = targetProfile.ToString().ToLower() },
                    from_snapshot = fromSnap
                });
            }
            else
            {
                Console.WriteLine($"[DRY RUN] Would clone machine '{src}' -> '{dst}'");
                Console.WriteLine($"  Profile: {targetProfile.ToString().ToLower()}");
                if (fromSnap != null)
                    Console.WriteLine($"  From snapshot: {fromSnap}");
            }
            return ExitCodes.Success;
        }

        // Create new config based on source
        var newConfig = new MachineConfig
        {
            Schema = 1,
            Name = dst,
            Owner = srcConfig.Owner,
            Profile = targetProfile,
            Image = srcConfig.Image,
            Network = srcConfig.Network,
            Devices = srcConfig.Devices,
            Resources = srcConfig.Resources,
            Bind = new List<BindEntry>(srcConfig.Bind),
            Integration = srcConfig.Integration,
            Env = srcConfig.Env
        };

        ConfigManager.SaveMachineConfig(newConfig, uid);

        var machineDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", dst);
        Directory.CreateDirectory(machineDir);
        Directory.CreateDirectory(Path.Combine(machineDir, "rootfs"));
        Directory.CreateDirectory(Path.Combine(machineDir, "home"));
        Directory.CreateDirectory(Path.Combine(machineDir, "snapshots"));

        // Initialize state
        Configuration.StateManager.SetState(dst, uid, MachineState.Stopped);

        if (json)
        {
            OutputHelper.WriteJson(new
            {
                schema = 1,
                ok = true,
                source = src,
                machine = new
                {
                    name = dst,
                    profile = targetProfile.ToString().ToLower(),
                    state = "stopped"
                }
            });
        }
        else if (!quiet)
        {
            Console.WriteLine($"Cloned machine '{src}' -> '{dst}'");
            Console.WriteLine($"  Profile: {targetProfile.ToString().ToLower()}");
            Console.WriteLine($"  Image: {newConfig.Image.Name}");
            Console.WriteLine($"  State: stopped");
            Console.WriteLine();
            Console.WriteLine("Note: Actual cloning requires Linux with btrfs snapshots.");
            Console.WriteLine("This is a mock on Windows.");
        }

        return ExitCodes.Success;
    }
}

public class RenameCommand : Command
{
    public override string Name => "rename";
    public override string Description => "Rename a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        var nonOptionArgs = args.Where(a => !a.StartsWith("-")).ToList();
        if (nonOptionArgs.Count < 2)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace rename <old> <new>",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var oldName = nonOptionArgs[0];
        var newName = nonOptionArgs[1];

        // Validate new name
        if (!MachineResolver.IsValidMachineName(newName))
        {
            OutputHelper.WriteError("E_INVALID_NAME", $"Invalid machine name '{newName}'. Must match [a-z][a-z0-9-]{{0,31}}.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        if (MachineResolver.IsReservedWord(newName))
        {
            OutputHelper.WriteError("E_RESERVED_NAME", $"Machine name '{newName}' is a reserved word.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(oldName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{oldName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        var currentState = Configuration.StateManager.GetState(oldName, uid);
        if (currentState == MachineState.Running)
        {
            OutputHelper.WriteError("E_MACHINE_RUNNING", $"Machine '{oldName}' is running. Stop it before rename.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var existingNames = ConfigManager.GetMachineNames(uid);
        if (existingNames.Contains(newName))
        {
            OutputHelper.WriteError("E_MACHINE_EXISTS", $"Machine '{newName}' already exists.", json: json);
            return ExitCodes.InvalidArguments;
        }

        // Rename directory
        var oldDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", oldName);
        var newDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", newName);
        if (Directory.Exists(oldDir))
        {
            Directory.Move(oldDir, newDir);
        }

        // Update state
        Configuration.StateManager.RemoveState(oldName, uid);
        Configuration.StateManager.SetState(newName, uid, currentState);
        var lastStarted = Configuration.StateManager.GetLastStartedAt(oldName, uid);
        if (lastStarted.HasValue)
            Configuration.StateManager.SetLastStartedAt(newName, uid, lastStarted.Value);

        // Update config
        config.Name = newName;
        ConfigManager.SaveMachineConfig(config, uid);

        if (json)
        {
            OutputHelper.WriteJson(new
            {
                schema = 1,
                ok = true,
                old_name = oldName,
                new_name = newName
            });
        }
        else if (!quiet)
        {
            Console.WriteLine($"Renamed machine '{oldName}' -> '{newName}'");
        }

        return ExitCodes.Success;
    }
}

public class PsCommand : Command
{
    public override string Name => "ps";
    public override string Description => "List running sessions";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var machineName = args.FirstOrDefault(a => !a.StartsWith("-"));
        var showPorts = args.Contains("--ports");

        if (machineName == null)
        {
            // List all machines' sessions
            var uid = ConfigManager.GetCurrentUid();
            var machineNames = ConfigManager.GetMachineNames(uid);
            Console.WriteLine($"{"MACHINE",-20} {"SESSION",-12} {"PID",-8} {"COMMAND"}");
            Console.WriteLine(new string('-', 60));
            Console.WriteLine("  (no running sessions)");
            Console.WriteLine();
            Console.WriteLine("Note: Actual process listing requires Linux.");
        }
        else
        {
            Console.WriteLine($"Sessions for machine '{machineName}':");
            Console.WriteLine("  (none)");
            Console.WriteLine();
            Console.WriteLine("Note: Actual process listing requires Linux.");
        }

        return await Task.FromResult(0);
    }
}

public class KillCommand : Command
{
    public override string Name => "kill";
    public override string Description => "Kill a running session";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace kill [-s <sig>] [--tree] [--force] <machine> <session-id>");
            return (int)ExitCode.InvalidArguments;
        }

        var machineName = args[^2];
        var sessionId = args[^1];

        Console.WriteLine($"Killing session '{sessionId}' in machine '{machineName}'...");
        Console.WriteLine("Note: Actual kill requires Linux.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class LogsCommand : Command
{
    public override string Name => "logs";
    public override string Description => "Show machine logs";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace logs [-f] [-n <N>] [--audit] <machine>");
            return (int)ExitCode.InvalidArguments;
        }

        var follow = args.Contains("-f");
        var audit = args.Contains("--audit");
        var machineName = args.Last(a => !a.StartsWith("-"));

        Console.WriteLine($"Logs for machine '{machineName}':");
        Console.WriteLine("  (no logs)");
        Console.WriteLine();
        Console.WriteLine("Note: Actual logs require Linux with journald.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class PortsCommand : Command
{
    public override string Name => "ports";
    public override string Description => "Show port forwarding";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var machineName = args.FirstOrDefault(a => !a.StartsWith("-"));

        if (machineName == null)
        {
            Console.WriteLine("Port forwarding for all machines:");
            Console.WriteLine("  (none)");
        }
        else
        {
            Console.WriteLine($"Port forwarding for machine '{machineName}':");
            Console.WriteLine("  (none)");
        }
        Console.WriteLine();
        Console.WriteLine("Note: Actual port forwarding requires Linux with pasta.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class ExportCommand : Command
{
    public override string Name => "export";
    public override string Description => "Export a machine to archive";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace export <machine> <file> [--live] [--no-home] [--encrypt]");
            return (int)ExitCode.InvalidArguments;
        }

        var machineName = args[0];
        var file = args[1];
        var live = args.Contains("--live");
        var noHome = args.Contains("--no-home");
        var encrypt = args.Contains("--encrypt");

        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            WriteError($"Machine '{machineName}' not found.");
            return (int)ExitCode.NotFound;
        }

        Console.WriteLine($"Exporting machine '{machineName}' to '{file}'...");
        Console.WriteLine($"  Live: {live}");
        Console.WriteLine($"  Include HOME: {!noHome}");
        Console.WriteLine($"  Encrypt: {encrypt}");
        Console.WriteLine();
        Console.WriteLine("WARNING: Archives may contain SSH keys and tokens in HOME.");
        Console.WriteLine("Note: Actual export requires Linux.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class ImportCommand : Command
{
    public override string Name => "import";
    public override string Description => "Import a machine from archive";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace import <name> <file> [--new-identity] [--remap-owner]");
            return (int)ExitCode.InvalidArguments;
        }

        var name = args[0];
        var file = args[1];
        var newIdentity = args.Contains("--new-identity");
        var remapOwner = args.Contains("--remap-owner");

        if (!File.Exists(file))
        {
            WriteError($"Archive file '{file}' not found.");
            return (int)ExitCode.NotFound;
        }

        Console.WriteLine($"Importing machine '{name}' from '{file}'...");
        Console.WriteLine($"  New identity: {newIdentity}");
        Console.WriteLine($"  Remap owner: {remapOwner}");
        Console.WriteLine();
        Console.WriteLine("WARNING: Importing an untrusted archive is equivalent to running its creator's code.");
        Console.WriteLine("Note: Actual import requires Linux.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class PathCommand : Command
{
    public override string Name => "path";
    public override string Description => "Convert paths between host and guest";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace path <machine> [--guest] <path>");
            return (int)ExitCode.InvalidArguments;
        }

        var machineName = args[0];
        var toGuest = args.Contains("--guest");
        var path = args.Last(a => !a.StartsWith("-"));

        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            WriteError($"Machine '{machineName}' not found.");
            return (int)ExitCode.NotFound;
        }

        if (toGuest)
        {
            Console.WriteLine($"Host path '{path}' -> Guest path '{path}' (same-path bind)");
        }
        else
        {
            Console.WriteLine($"Guest path '{path}' -> Host path '{path}' (same-path bind)");
        }
        Console.WriteLine();
        Console.WriteLine("Note: Path conversion depends on bind configuration.");

        return await Task.FromResult(0);
    }
}

public class LinkCommand : Command
{
    public override string Name => "link";
    public override string Description => "Create host-side entry points";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace link <machine> <cmd> [--as <name>] [--force]");
            WriteError("       subspace link <machine> --handle <scheme> --app <id>");
            return (int)ExitCode.InvalidArguments;
        }

        var machineName = args[0];
        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            WriteError($"Machine '{machineName}' not found.");
            return (int)ExitCode.NotFound;
        }

        if (args.Contains("--handle"))
        {
            var schemeIndex = Array.IndexOf(args, "--handle");
            var appIndex = Array.IndexOf(args, "--app");
            if (schemeIndex < 0 || appIndex < 0 || schemeIndex + 1 >= args.Length || appIndex + 1 >= args.Length)
            {
                WriteError("Usage: subspace link <machine> --handle <scheme> --app <id>");
                return (int)ExitCode.InvalidArguments;
            }
            var scheme = args[schemeIndex + 1];
            var appId = args[appIndex + 1];
            Console.WriteLine($"Creating URI handler for scheme '{scheme}' -> app '{appId}' in machine '{machineName}'...");
        }
        else
        {
            var cmd = args[1];
            string? asName = null;
            var asIndex = Array.IndexOf(args, "--as");
            if (asIndex >= 0 && asIndex + 1 < args.Length)
            {
                asName = args[asIndex + 1];
            }
            var linkName = asName ?? cmd;
            Console.WriteLine($"Creating command shim '{linkName}' -> '{cmd}' in machine '{machineName}'...");
            Console.WriteLine($"  Shim location: ~/.local/bin/{linkName}");
        }

        Console.WriteLine("Note: Actual link creation requires Linux.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class UnlinkCommand : Command
{
    public override string Name => "unlink";
    public override string Description => "Remove host-side entry points";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace unlink <machine> <target>");
            return (int)ExitCode.InvalidArguments;
        }

        var machineName = args[0];
        var target = args[1];

        Console.WriteLine($"Removing link '{target}' from machine '{machineName}'...");
        Console.WriteLine("Note: Actual unlink requires Linux.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class LaunchCommand : Command
{
    public override string Name => "launch";
    public override string Description => "Launch a GUI app in a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length < 2)
        {
            WriteError("Usage: subspace launch <machine> <app-id> [<file|uri>...]");
            return (int)ExitCode.InvalidArguments;
        }

        var machineName = args[0];
        var appId = args[1];
        var files = args.Skip(2).ToArray();

        Console.WriteLine($"Launching app '{appId}' in machine '{machineName}'...");
        if (files.Length > 0)
        {
            Console.WriteLine($"  Files/URIs: {string.Join(", ", files)}");
        }
        Console.WriteLine();
        Console.WriteLine("Note: Actual app launch requires Linux with Wayland.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class UseCommand : Command
{
    public override string Name => "use";
    public override string Description => "Set default machine for current directory";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace use <machine>");
            return (int)ExitCode.InvalidArguments;
        }

        var machineName = args[0];
        var uid = ConfigManager.GetCurrentUid();
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            WriteError($"Machine '{machineName}' not found.");
            return (int)ExitCode.NotFound;
        }

        var cwd = Directory.GetCurrentDirectory();
        var subspaceFile = Path.Combine(cwd, ".subspace");
        File.WriteAllText(subspaceFile, machineName + "\n");

        // Add to trusted
        var trusted = ConfigManager.LoadTrustedDirs();
        trusted.Add(cwd);
        ConfigManager.SaveTrustedDirs(trusted);

        Console.WriteLine($"Set default machine '{machineName}' for '{cwd}'");
        Console.WriteLine($"Created .subspace file and added directory to trusted list.");

        return await Task.FromResult(0);
    }
}

public class RetainedCommand : Command
{
    public override string Name => "retained";
    public override string Description => "Manage retained HOME directories";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace retained <ls|rm> ...");
            return (int)ExitCode.InvalidArguments;
        }

        var subcommand = args[0];
        var retainedPath = Path.Combine(ConfigManager.GetStorePath(), "retained");

        switch (subcommand)
        {
            case "ls":
                if (!Directory.Exists(retainedPath))
                {
                    Console.WriteLine("No retained HOME directories.");
                    return 0;
                }
                var items = Directory.GetDirectories(retainedPath).Select(Path.GetFileName).Cast<string>().ToList();
                if (items.Count == 0)
                {
                    Console.WriteLine("No retained HOME directories.");
                }
                else
                {
                    Console.WriteLine("Retained HOME directories:");
                    foreach (var item in items)
                    {
                        Console.WriteLine($"  {item}");
                    }
                }
                break;

            case "rm":
                if (args.Length < 2)
                {
                    WriteError("Usage: subspace retained rm <id>");
                    return (int)ExitCode.InvalidArguments;
                }
                var id = args[1];
                var itemPath = Path.Combine(retainedPath, id);
                if (Directory.Exists(itemPath))
                {
                    Directory.Delete(itemPath, true);
                    Console.WriteLine($"Removed retained HOME '{id}'.");
                }
                else
                {
                    WriteError($"Retained HOME '{id}' not found.");
                    return (int)ExitCode.NotFound;
                }
                break;

            default:
                WriteError($"Unknown retained subcommand: {subcommand}");
                return (int)ExitCode.InvalidArguments;
        }

        return await Task.FromResult(0);
    }
}

public class RecipeCommand : Command
{
    public override string Name => "recipe";
    public override string Description => "Manage provisioning recipes";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace recipe <ls|apply> ...");
            return (int)ExitCode.InvalidArguments;
        }

        var subcommand = args[0];

        switch (subcommand)
        {
            case "ls":
                Console.WriteLine("Available recipes:");
                Console.WriteLine("  steam (default)");
                Console.WriteLine();
                Console.WriteLine("Note: Recipes require Linux.");
                break;

            case "apply":
                if (args.Length < 3)
                {
                    WriteError("Usage: subspace recipe apply <machine> <name>");
                    return (int)ExitCode.InvalidArguments;
                }
                var machineName = args[1];
                var recipeName = args[2];
                Console.WriteLine($"Applying recipe '{recipeName}' to machine '{machineName}'...");
                Console.WriteLine("Note: Actual recipe apply requires Linux.");
                Console.WriteLine("This is a mock on Windows.");
                break;

            default:
                WriteError($"Unknown recipe subcommand: {subcommand}");
                return (int)ExitCode.InvalidArguments;
        }

        return await Task.FromResult(0);
    }
}

public class CompletionsCommand : Command
{
    public override string Name => "completions";
    public override string Description => "Generate shell completions";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            WriteError("Usage: subspace completions <shell>");
            WriteError("  Supported shells: bash, zsh, fish");
            return (int)ExitCode.InvalidArguments;
        }

        var shell = args[0].ToLower();
        Console.WriteLine($"# {shell} completions for subspace");
        Console.WriteLine("# Note: Actual completion generation requires the full CLI.");
        Console.WriteLine($"# Place this in your {shell} configuration.");

        return await Task.FromResult(0);
    }
}
