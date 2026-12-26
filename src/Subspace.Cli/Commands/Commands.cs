using Subspace.Cli.Configuration;

namespace Subspace.Cli.Commands;

public class LsCommand : Command
{
    public override string Name => "ls";
    public override string Description => "List machines";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var showAll = args.Contains("-a") || args.Contains("--all");
        var allUsers = args.Contains("--all-users");
        var namesOnly = args.Contains("--names");
        var json = args.Contains("--json");

        var uid = ConfigManager.GetCurrentUid();
        var machineNames = ConfigManager.GetMachineNames(uid);

        if (namesOnly)
        {
            foreach (var name in machineNames)
            {
                Console.WriteLine(name);
            }
            return 0;
        }

        if (json)
        {
            var machines = machineNames.Select(name =>
            {
                var config = ConfigManager.LoadMachineConfig(name, uid);
                return new
                {
                    schema = 1,
                    name,
                    uid,
                    state = Configuration.StateManager.GetState(name, uid).ToString().ToLower(),
                    profile = config?.Profile.ToString().ToLower() ?? "unknown",
                    image = config?.Image.Name ?? "unknown"
                };
            }).ToList();
            OutputHelper.WriteJson(new { schema = 1, machines });
            return ExitCodes.Success;
        }

        if (machineNames.Count == 0)
        {
            Console.WriteLine("No machines found.");
            Console.WriteLine("Create one with: subspace new <name> <image>");
            return 0;
        }

        Console.WriteLine($"{"NAME",-20} {"STATE",-12} {"PROFILE",-12} {"IMAGE"}");
        Console.WriteLine(new string('-', 60));

        foreach (var name in machineNames)
        {
            var config = ConfigManager.LoadMachineConfig(name, uid);
            var profile = config?.Profile.ToString().ToLower() ?? "unknown";
            var image = config?.Image.Name ?? "unknown";
            var state = Configuration.StateManager.GetState(name, uid).ToString().ToLower();
            Console.WriteLine($"{name,-20} {state,-12} {profile,-12} {image}");
        }

        return await Task.FromResult(0);
    }
}

public class InfoCommand : Command
{
    public override string Name => "info";
    public override string Description => "Show machine information";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        // Resolve machine name
        var explicitName = args.FirstOrDefault(a => !a.StartsWith("-"));
        var machineName = MachineResolver.ResolveMachine(explicitName, quiet);
        if (machineName == null)
        {
            OutputHelper.WriteError("E_NO_MACHINE", "No machine specified and could not be resolved.",
                remedy: "Usage: subspace info <machine>", json: json);
            return ExitCodes.InvalidArguments;
        }

        var uid = ConfigManager.GetCurrentUid();

        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        if (json)
        {
            var state = Configuration.StateManager.GetState(machineName, uid);
            var info = new
            {
                schema = 1,
                name = config.Name,
                profile = config.Profile.ToString().ToLower(),
                state = state.ToString().ToLower(),
                image = new { config.Image.Name, config.Image.Base },
                owner = new { config.Owner.Uid, config.Owner.Gid, config.Owner.User },
                autostart = config.Autostart.ToString().ToLower(),
                network = new { mode = config.Network.Mode.ToString().ToLower() },
                devices = config.Devices.Classes.Select(c => c.ToString().ToLower()).ToList(),
                integration = new
                {
                    wayland = config.Integration.Wayland.ToString().ToLower(),
                    audio = config.Integration.Audio.ToString().ToLower()
                }
            };
            OutputHelper.WriteJson(info);
            return ExitCodes.Success;
        }

        var currentState = Configuration.StateManager.GetState(machineName, uid);
        Console.WriteLine($"Machine: {config.Name}");
        Console.WriteLine($"  Profile: {config.Profile.ToString().ToLower()}");
        Console.WriteLine($"  State: {currentState.ToString().ToLower()}");
        Console.WriteLine($"  Image: {config.Image.Name}");
        Console.WriteLine($"  Owner: {config.Owner.User} (uid={config.Owner.Uid}, gid={config.Owner.Gid})");
        Console.WriteLine($"  Autostart: {config.Autostart.ToString().ToLower()}");
        Console.WriteLine($"  Network: {config.Network.Mode.ToString().ToLower()}");
        Console.WriteLine($"  Devices: {string.Join(", ", config.Devices.Classes.Select(c => c.ToString().ToLower()))}");
        Console.WriteLine($"  Wayland: {config.Integration.Wayland.ToString().ToLower()}");
        Console.WriteLine($"  Audio: {config.Integration.Audio.ToString().ToLower()}");

        return await Task.FromResult(ExitCodes.Success);
    }
}

public class NewCommand : Command
{
    public override string Name => "new";
    public override string Description => "Create a new machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var dryRun = args.Contains("--dry-run");
        var yes = args.Contains("-y") || args.Contains("--yes");
        var quiet = args.Contains("-q");

        if (args.Length < 2 || args[0].StartsWith("-"))
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace new <name> <image> [--profile integrated|isolated] [--dry-run] [-y]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var name = args[0];
        var image = args[1];

        // Validate machine name
        if (!MachineResolver.IsValidMachineName(name))
        {
            OutputHelper.WriteError("E_INVALID_NAME", $"Invalid machine name '{name}'. Must match [a-z][a-z0-9-]{{0,31}}.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        if (MachineResolver.IsReservedWord(name))
        {
            OutputHelper.WriteError("E_RESERVED_NAME", $"Machine name '{name}' is a reserved word.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        // Parse options
        Models.MachineProfile? profile = null;
        for (int i = 2; i < args.Length; i++)
        {
            if (args[i] == "--profile" && i + 1 < args.Length)
            {
                profile = args[i + 1].ToLower() == "isolated"
                    ? Models.MachineProfile.Isolated
                    : Models.MachineProfile.Integrated;
                i++;
            }
        }

        // If no profile specified, try to get from user config or prompt
        if (profile == null)
        {
            var userConfig = ConfigManager.LoadUserConfig();
            if (!string.IsNullOrWhiteSpace(userConfig.DefaultProfile))
            {
                profile = userConfig.DefaultProfile.ToLower() == "isolated"
                    ? Models.MachineProfile.Isolated
                    : Models.MachineProfile.Integrated;
            }
            else if (!quiet && !yes)
            {
                // Interactive profile selection
                Console.Error.WriteLine("Select profile:");
                Console.Error.WriteLine("  integrated - Trustworthy workloads (GUI, Steam, IDE, GPU)");
                Console.Error.WriteLine("  isolated   - CLI/Web development (UID isolation)");
                Console.Error.Write("Profile [integrated/isolated]: ");
                var input = Console.ReadLine();
                profile = input?.ToLower() == "isolated"
                    ? Models.MachineProfile.Isolated
                    : Models.MachineProfile.Integrated;
            }
            else
            {
                profile = Models.MachineProfile.Integrated; // default for non-interactive
            }
        }

        var uid = ConfigManager.GetCurrentUid();
        var existingNames = ConfigManager.GetMachineNames(uid);
        if (existingNames.Contains(name))
        {
            OutputHelper.WriteError("E_MACHINE_EXISTS", $"Machine '{name}' already exists.",
                remedy: "Use a different name or 'subspace rm' to remove it.", json: json);
            return ExitCodes.InvalidArguments;
        }

        // Create machine config
        var config = new Models.MachineConfig
        {
            Schema = 1,
            Name = name,
            Owner = new Models.Owner
            {
                Uid = uid,
                Gid = uid,
                User = ConfigManager.GetCurrentUserName()
            },
            Profile = profile.Value,
            Image = new Models.ImageRef
            {
                Name = image,
                Base = $"{image.Replace(":", "-")}-base"
            },
            Network = new Models.NetworkConfig
            {
                Mode = Models.NetworkMode.Pasta
            },
            Devices = new Models.DevicesConfig
            {
                Classes = profile.Value == Models.MachineProfile.Integrated
                    ? new List<Models.DeviceClass> { Models.DeviceClass.Gpu }
                    : new List<Models.DeviceClass>()
            },
            Integration = new Models.IntegrationConfig
            {
                Wayland = Models.WaylandMode.SecurityContext,
                X11 = true,
                Audio = Models.AudioMode.Playback
            }
        };

        // Set default device classes based on profile
        if (profile.Value == Models.MachineProfile.Integrated && config.Devices.Classes.Count == 0)
        {
            config.Devices.Classes.Add(Models.DeviceClass.Gpu);
        }

        if (dryRun)
        {
            var dryRunInfo = new
            {
                schema = 1,
                dry_run = true,
                action = "create",
                machine = new
                {
                    name,
                    profile = profile.Value.ToString().ToLower(),
                    image,
                    uid
                }
            };
            if (json)
            {
                OutputHelper.WriteJson(dryRunInfo);
            }
            else
            {
                Console.WriteLine($"[DRY RUN] Would create machine '{name}'");
                Console.WriteLine($"  Profile: {profile.Value.ToString().ToLower()}");
                Console.WriteLine($"  Image: {image}");
                Console.WriteLine($"  UID: {uid}");
            }
            return ExitCodes.Success;
        }

        ConfigManager.SaveMachineConfig(config, uid);

        // Create machine directory structure
        var machineDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", name);
        Directory.CreateDirectory(machineDir);
        Directory.CreateDirectory(Path.Combine(machineDir, "rootfs"));
        Directory.CreateDirectory(Path.Combine(machineDir, "home"));
        Directory.CreateDirectory(Path.Combine(machineDir, "snapshots"));

        // Initialize state
        Configuration.StateManager.SetState(name, uid, Models.MachineState.Stopped);

        if (json)
        {
            OutputHelper.WriteJson(new
            {
                schema = 1,
                ok = true,
                machine = new
                {
                    name,
                    profile = profile.Value.ToString().ToLower(),
                    image,
                    state = "stopped",
                    path = machineDir
                }
            });
        }
        else
        {
            Console.WriteLine($"Created machine '{name}'");
            Console.WriteLine($"  Profile: {profile.Value.ToString().ToLower()}");
            Console.WriteLine($"  Image: {image}");
            Console.WriteLine($"  Path: {machineDir}");
            Console.WriteLine($"  State: stopped");
            Console.WriteLine();
            Console.WriteLine("Note: This is a Windows implementation. Actual container");
            Console.WriteLine("creation requires Linux with systemd-nspawn.");
            Console.WriteLine("Use 'subspace start " + name + "' to start (will be mocked).");
        }

        return ExitCodes.Success;
    }
}

public class StartCommand : Command
{
    public override string Name => "start";
    public override string Description => "Start a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        var uid = ConfigManager.GetCurrentUid();
        var machineNames = new List<string>();

        if (args.Contains("--all"))
        {
            machineNames = ConfigManager.GetMachineNames(uid);
        }
        else
        {
            var explicitNames = args.Where(a => !a.StartsWith("-")).ToList();
            if (explicitNames.Count > 0)
            {
                machineNames = explicitNames;
            }
            else
            {
                // Try to resolve from environment/.subspace/default
                var resolved = MachineResolver.ResolveMachine(null, quiet);
                if (resolved != null)
                    machineNames.Add(resolved);
            }
        }

        if (machineNames.Count == 0)
        {
            OutputHelper.WriteError("E_NO_MACHINE", "No machines specified.",
                remedy: "Usage: subspace start <machine>... | --all", json: json);
            return ExitCodes.InvalidArguments;
        }

        var failed = 0;
        var results = new List<object>();
        foreach (var name in machineNames)
        {
            var config = ConfigManager.LoadMachineConfig(name, uid);
            if (config == null)
            {
                OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{name}' not found.", json: json && machineNames.Count == 1);
                failed++;
                results.Add(new { name, ok = false, error = "not found" });
                continue;
            }

            var currentState = Configuration.StateManager.GetState(name, uid);
            if (currentState == Models.MachineState.Running)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Machine '{name}' is already running.");
                results.Add(new { name, ok = true, state = "running", message = "already running" });
                continue;
            }

            if (!quiet)
            {
                Console.Error.WriteLine($"Starting machine '{name}'...");
                Console.Error.WriteLine($"  Image: {config.Image.Name}");
                Console.Error.WriteLine($"  Profile: {config.Profile.ToString().ToLower()}");
            }

            // Simulate state transition
            Configuration.StateManager.SetState(name, uid, Models.MachineState.Starting);
            System.Threading.Thread.Sleep(100); // Simulate startup time
            Configuration.StateManager.SetState(name, uid, Models.MachineState.Running);
            Configuration.StateManager.SetLastStartedAt(name, uid, DateTime.Now);

            if (!quiet)
            {
                Console.Error.WriteLine($"  State: running");
                Console.Error.WriteLine();
                Console.Error.WriteLine("Note: Actual container start requires Linux with systemd-nspawn.");
                Console.Error.WriteLine("This is a mock start on Windows.");
            }
            results.Add(new { name, ok = true, state = "running" });
        }

        if (json)
        {
            OutputHelper.WriteJson(new { schema = 1, results });
        }

        return failed > 0 ? ExitCodes.PartialFailure : ExitCodes.Success;
    }
}

public class StopCommand : Command
{
    public override string Name => "stop";
    public override string Description => "Stop a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        var uid = ConfigManager.GetCurrentUid();
        var machineNames = new List<string>();

        if (args.Contains("--all"))
        {
            machineNames = ConfigManager.GetMachineNames(uid);
        }
        else
        {
            var explicitNames = args.Where(a => !a.StartsWith("-")).ToList();
            if (explicitNames.Count > 0)
            {
                machineNames = explicitNames;
            }
            else
            {
                var resolved = MachineResolver.ResolveMachine(null, quiet);
                if (resolved != null)
                    machineNames.Add(resolved);
            }
        }

        if (machineNames.Count == 0)
        {
            OutputHelper.WriteError("E_NO_MACHINE", "No machines specified.",
                remedy: "Usage: subspace stop <machine>... | --all", json: json);
            return ExitCodes.InvalidArguments;
        }

        var failed = 0;
        var results = new List<object>();
        foreach (var name in machineNames)
        {
            var config = ConfigManager.LoadMachineConfig(name, uid);
            if (config == null)
            {
                OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{name}' not found.", json: json && machineNames.Count == 1);
                failed++;
                results.Add(new { name, ok = false, error = "not found" });
                continue;
            }

            var currentState = Configuration.StateManager.GetState(name, uid);
            if (currentState != Models.MachineState.Running)
            {
                if (!quiet)
                    Console.Error.WriteLine($"Machine '{name}' is not running (state: {currentState.ToString().ToLower()}).");
                results.Add(new { name, ok = true, state = currentState.ToString().ToLower(), message = "not running" });
                continue;
            }

            if (!quiet)
                Console.Error.WriteLine($"Stopping machine '{name}'...");

            Configuration.StateManager.SetState(name, uid, Models.MachineState.Stopping);
            System.Threading.Thread.Sleep(100); // Simulate shutdown time
            Configuration.StateManager.SetState(name, uid, Models.MachineState.Stopped);

            if (!quiet)
            {
                Console.Error.WriteLine($"  State: stopped");
                Console.Error.WriteLine("Note: Mock stop on Windows.");
            }
            results.Add(new { name, ok = true, state = "stopped" });
        }

        if (json)
        {
            OutputHelper.WriteJson(new { schema = 1, results });
        }

        return failed > 0 ? ExitCodes.PartialFailure : ExitCodes.Success;
    }
}

public class RunCommand : Command
{
    public override string Name => "run";
    public override string Description => "Run a command in a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        string? machineName;
        string[] commandArgs;
        bool quiet = args.Contains("-q");

        // Check for abbreviated form: subspace <machine> [--] [<cmd>...]
        // If first arg is not a reserved word, treat it as machine name
        if (args.Length > 0 && !MachineResolver.IsReservedWord(args[0]) && !args[0].StartsWith("-"))
        {
            // Abbreviated form: subspace <machine> [--] [<cmd>...]
            machineName = args[0];
            var dashDashIndex = Array.IndexOf(args, "--");
            commandArgs = dashDashIndex >= 0 && dashDashIndex + 1 < args.Length
                ? args.Skip(dashDashIndex + 1).ToArray()
                : args.Skip(1).ToArray();
        }
        else
        {
            // Formal form: subspace run [opts] <machine> [--] [<cmd>...]
            // Parse options first
            var machineIndex = -1;
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("-") && !args[i].Contains("="))
                {
                    // Check if this looks like a machine name (not an option value)
                    var prev = i > 0 ? args[i - 1] : "";
                    if (prev != "-u" && prev != "-w" && prev != "-e" && prev != "--status-fd")
                    {
                        machineIndex = i;
                        break;
                    }
                }
            }

            if (machineIndex < 0)
            {
                // Try to resolve from environment/.subspace/default
                machineName = MachineResolver.ResolveMachine(null, quiet);
                if (machineName == null)
                {
                    WriteError("No machine specified. Usage: subspace run <machine> [--] [<cmd>...]");
                    return (int)Models.ExitCode.InvalidArguments;
                }
                // Find -- separator for command args
                var ddIndex = Array.IndexOf(args, "--");
                commandArgs = ddIndex >= 0 && ddIndex + 1 < args.Length
                    ? args.Skip(ddIndex + 1).ToArray()
                    : Array.Empty<string>();
            }
            else
            {
                machineName = args[machineIndex];
                var dashDashIndex = Array.IndexOf(args, "--");
                commandArgs = dashDashIndex >= 0 && dashDashIndex + 1 < args.Length
                    ? args.Skip(dashDashIndex + 1).ToArray()
                    : args.Skip(machineIndex + 1).ToArray();
            }
        }

        var uid = ConfigManager.GetCurrentUid();

        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            WriteError($"Machine '{machineName}' not found.");
            return (int)Models.ExitCode.NotFound;
        }

        // Check if machine is running (auto-start if needed)
        var state = Configuration.StateManager.GetState(machineName, uid);
        if (state != Models.MachineState.Running)
        {
            if (args.Contains("--no-start"))
            {
                WriteError($"Machine '{machineName}' is not running. Use 'subspace start {machineName}' first or remove --no-start.");
                return (int)Models.ExitCode.NotFound;
            }
            // Auto-start
            Console.Error.WriteLine($"Starting machine '{machineName}'...");
            Configuration.StateManager.SetState(machineName, uid, Models.MachineState.Starting);
            System.Threading.Thread.Sleep(50);
            Configuration.StateManager.SetState(machineName, uid, Models.MachineState.Running);
            Configuration.StateManager.SetLastStartedAt(machineName, uid, DateTime.Now);
        }

        if (commandArgs.Length == 0)
        {
            // Interactive shell
            Console.WriteLine($"Starting interactive shell in machine '{machineName}'...");
            Console.WriteLine("Note: Actual container execution requires Linux with systemd-nspawn.");
            Console.WriteLine("This is a mock on Windows.");
            return 0;
        }

        var cmd = string.Join(" ", commandArgs);
        Console.WriteLine($"Running in machine '{machineName}': {cmd}");
        Console.WriteLine("Note: Actual command execution requires Linux with systemd-nspawn.");
        Console.WriteLine("This is a mock on Windows.");

        return await Task.FromResult(0);
    }
}

public class RmCommand : Command
{
    public override string Name => "rm";
    public override string Description => "Remove a machine";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var force = args.Contains("-f") || args.Contains("--force");
        var keepHome = args.Contains("--keep-home");
        var dryRun = args.Contains("--dry-run");
        var yes = args.Contains("-y") || args.Contains("--yes");
        var json = args.Contains("--json");
        var quiet = args.Contains("-q");

        var uid = ConfigManager.GetCurrentUid();
        var machineNames = new List<string>();

        var explicitNames = args.Where(a => !a.StartsWith("-")).ToList();
        if (explicitNames.Count > 0)
        {
            machineNames = explicitNames;
        }
        else
        {
            var resolved = MachineResolver.ResolveMachine(null, quiet);
            if (resolved != null)
                machineNames.Add(resolved);
        }

        if (machineNames.Count == 0)
        {
            OutputHelper.WriteError("E_NO_MACHINE", "No machines specified.",
                remedy: "Usage: subspace rm [-f] [--keep-home] [--dry-run] [-y] <machine>...", json: json);
            return ExitCodes.InvalidArguments;
        }

        var failed = 0;
        var results = new List<object>();

        foreach (var name in machineNames)
        {
            var config = ConfigManager.LoadMachineConfig(name, uid);
            if (config == null)
            {
                OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{name}' not found.", json: json && machineNames.Count == 1);
                failed++;
                results.Add(new { name, ok = false, error = "not found" });
                continue;
            }

            var currentState = Configuration.StateManager.GetState(name, uid);
            if (currentState == Models.MachineState.Running && !force)
            {
                OutputHelper.WriteError("E_MACHINE_RUNNING", $"Machine '{name}' is running. Use -f to force removal.",
                    json: json && machineNames.Count == 1);
                failed++;
                results.Add(new { name, ok = false, error = "running" });
                continue;
            }

            if (dryRun)
            {
                var dryRunInfo = new
                {
                    name,
                    action = "remove",
                    dry_run = true,
                    keep_home = keepHome,
                    would_delete = new[] { "rootfs", "snapshots" },
                    would_retain = keepHome ? new[] { "home" } : Array.Empty<string>()
                };
                results.Add(dryRunInfo);
                if (!json && !quiet)
                {
                    Console.WriteLine($"[DRY RUN] Would remove machine '{name}'");
                    Console.WriteLine($"  Rootfs and snapshots would be deleted");
                    if (keepHome)
                        Console.WriteLine($"  HOME would be retained");
                }
                continue;
            }

            if (!yes && !force && !quiet)
            {
                Console.Write($"Remove machine '{name}' and all its data? [y/N] ");
                var response = Console.ReadLine();
                if (response?.ToLower() != "y" && response?.ToLower() != "yes")
                {
                    if (!quiet)
                        Console.WriteLine("Cancelled.");
                    results.Add(new { name, ok = true, cancelled = true });
                    continue;
                }
            }

            var machineDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", name);
            string? retainedPath = null;

            if (Directory.Exists(machineDir))
            {
                if (keepHome)
                {
                    // Move home to retained
                    var homePath = Path.Combine(machineDir, "home");
                    if (Directory.Exists(homePath))
                    {
                        retainedPath = Path.Combine(ConfigManager.GetStorePath(), "retained", $"{name}-{DateTime.Now:yyyyMMddHHmmss}");
                        Directory.CreateDirectory(retainedPath);
                        CopyDirectory(homePath, Path.Combine(retainedPath, "home"));
                        if (!quiet)
                            Console.Error.WriteLine($"HOME retained at: {retainedPath}");
                    }
                }
                Directory.Delete(machineDir, true);
                Configuration.StateManager.RemoveState(name, uid);
                if (!quiet)
                    Console.Error.WriteLine($"Removed machine '{name}'");
            }

            results.Add(new { name, ok = true, removed = true, retained_home = retainedPath });
        }

        if (json)
        {
            OutputHelper.WriteJson(new { schema = 1, results });
        }

        return failed > 0 ? ExitCodes.PartialFailure : ExitCodes.Success;
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
        }
        foreach (var dir in Directory.GetDirectories(source))
        {
            CopyDirectory(dir, Path.Combine(target, Path.GetFileName(dir)));
        }
    }
}

public class SnapshotCommand : Command
{
    public override string Name => "snapshot";
    public override string Description => "Manage snapshots";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        if (args.Length == 0)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace snapshot <create|ls|rm|restore> ...",
                json: args.Contains("--json"));
            return ExitCodes.InvalidArguments;
        }

        var json = args.Contains("--json");
        var quiet = args.Contains("-q");
        var subcommand = args[0];
        var uid = ConfigManager.GetCurrentUid();

        switch (subcommand)
        {
            case "create":
                return await SnapshotCreateAsync(args.Skip(1).ToArray(), uid, json, quiet);
            case "ls":
                return await SnapshotLsAsync(args.Skip(1).ToArray(), uid, json, quiet);
            case "rm":
                return await SnapshotRmAsync(args.Skip(1).ToArray(), uid, json, quiet);
            case "restore":
                return await SnapshotRestoreAsync(args.Skip(1).ToArray(), uid, json, quiet);
            default:
                OutputHelper.WriteError("E_UNKNOWN_SUBCOMMAND", $"Unknown snapshot subcommand: {subcommand}",
                    remedy: "Usage: subspace snapshot <create|ls|rm|restore> ...", json: json);
                return ExitCodes.InvalidArguments;
        }
    }

    private async Task<int> SnapshotCreateAsync(string[] args, int uid, bool json, bool quiet)
    {
        if (args.Length == 0)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace snapshot create <machine> [<snap>] [--label <text>]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineName = args[0];
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        var snapName = args.Length > 1 && !args[1].StartsWith("-")
            ? args[1]
            : $"snap-{DateTime.Now:yyyyMMddHHmmss}";

        string? label = null;
        var labelIndex = Array.IndexOf(args, "--label");
        if (labelIndex >= 0 && labelIndex + 1 < args.Length)
            label = args[labelIndex + 1];

        // Create snapshot directory
        var machineDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", machineName);
        var snapshotsDir = Path.Combine(machineDir, "snapshots");
        Directory.CreateDirectory(snapshotsDir);
        var snapDir = Path.Combine(snapshotsDir, snapName);
        Directory.CreateDirectory(snapDir);

        // Create metadata
        var meta = new Models.SnapshotMeta
        {
            Name = snapName,
            CreatedAt = DateTime.Now,
            Label = label,
            IncludesRootfs = true,
            IncludesHome = true
        };
        var metaPath = Path.Combine(snapDir, "meta.json");
        File.WriteAllText(metaPath, System.Text.Json.JsonSerializer.Serialize(meta,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

        // Simulate snapshot (copy marker files)
        Directory.CreateDirectory(Path.Combine(snapDir, "rootfs"));
        Directory.CreateDirectory(Path.Combine(snapDir, "home"));

        if (json)
        {
            OutputHelper.WriteJson(new
            {
                schema = 1,
                ok = true,
                snapshot = new { name = snapName, machine = machineName, created_at = meta.CreatedAt, label }
            });
        }
        else if (!quiet)
        {
            Console.WriteLine($"Created snapshot '{snapName}' for machine '{machineName}'");
            Console.WriteLine($"  Created: {meta.CreatedAt:yyyy-MM-dd HH:mm:ss}");
            if (label != null)
                Console.WriteLine($"  Label: {label}");
            Console.WriteLine();
            Console.WriteLine("Note: Snapshots are not backups. They are stored on the same");
            Console.WriteLine("store and do not protect against disk failure or accidental rm.");
            Console.WriteLine("Use 'subspace export' for off-site backup.");
        }

        return ExitCodes.Success;
    }

    private async Task<int> SnapshotLsAsync(string[] args, int uid, bool json, bool quiet)
    {
        if (args.Length == 0)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace snapshot ls <machine>",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineName = args[0];
        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        var machineDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", machineName);
        var snapshotsDir = Path.Combine(machineDir, "snapshots");
        var snapshots = new List<Models.SnapshotMeta>();

        if (Directory.Exists(snapshotsDir))
        {
            foreach (var snapDir in Directory.GetDirectories(snapshotsDir))
            {
                var metaPath = Path.Combine(snapDir, "meta.json");
                if (File.Exists(metaPath))
                {
                    try
                    {
                        var metaJson = File.ReadAllText(metaPath);
                        var meta = System.Text.Json.JsonSerializer.Deserialize<Models.SnapshotMeta>(metaJson);
                        if (meta != null)
                            snapshots.Add(meta);
                    }
                    catch { }
                }
            }
        }

        if (json)
        {
            OutputHelper.WriteJson(new { schema = 1, machine = machineName, snapshots });
        }
        else
        {
            Console.WriteLine($"Snapshots for machine '{machineName}':");
            if (snapshots.Count == 0)
            {
                Console.WriteLine("  (none)");
            }
            else
            {
                Console.WriteLine($"  {"NAME",-30} {"CREATED",-20} {"LABEL"}");
                foreach (var snap in snapshots.OrderByDescending(s => s.CreatedAt))
                {
                    Console.WriteLine($"  {snap.Name,-30} {snap.CreatedAt:yyyy-MM-dd HH:mm:ss}  {snap.Label ?? ""}");
                }
            }
        }

        return ExitCodes.Success;
    }

    private async Task<int> SnapshotRmAsync(string[] args, int uid, bool json, bool quiet)
    {
        var dryRun = args.Contains("--dry-run");
        var yes = args.Contains("-y") || args.Contains("--yes");

        var nonOptionArgs = args.Where(a => !a.StartsWith("-")).ToList();
        if (nonOptionArgs.Count < 2)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace snapshot rm [--dry-run] [-y] <machine> <snap>...",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineName = nonOptionArgs[0];
        var snapNames = nonOptionArgs.Skip(1).ToList();

        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        var machineDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", machineName);
        var snapshotsDir = Path.Combine(machineDir, "snapshots");
        var results = new List<object>();
        var failed = 0;

        foreach (var snapName in snapNames)
        {
            var snapDir = Path.Combine(snapshotsDir, snapName);
            if (!Directory.Exists(snapDir))
            {
                OutputHelper.WriteError("E_SNAPSHOT_NOT_FOUND", $"Snapshot '{snapName}' not found.", json: json);
                failed++;
                results.Add(new { name = snapName, ok = false, error = "not found" });
                continue;
            }

            if (dryRun)
            {
                results.Add(new { name = snapName, dry_run = true, would_remove = true });
                if (!json && !quiet)
                    Console.WriteLine($"[DRY RUN] Would remove snapshot '{snapName}'");
                continue;
            }

            if (!yes && !quiet)
            {
                Console.Write($"Remove snapshot '{snapName}'? [y/N] ");
                var response = Console.ReadLine();
                if (response?.ToLower() != "y" && response?.ToLower() != "yes")
                {
                    results.Add(new { name = snapName, ok = true, cancelled = true });
                    continue;
                }
            }

            Directory.Delete(snapDir, true);
            results.Add(new { name = snapName, ok = true, removed = true });
            if (!json && !quiet)
                Console.WriteLine($"Removed snapshot '{snapName}'");
        }

        if (json)
        {
            OutputHelper.WriteJson(new { schema = 1, results });
        }

        return failed > 0 ? ExitCodes.PartialFailure : ExitCodes.Success;
    }

    private async Task<int> SnapshotRestoreAsync(string[] args, int uid, bool json, bool quiet)
    {
        var dryRun = args.Contains("--dry-run");
        var yes = args.Contains("-y") || args.Contains("--yes");
        var noSafetySnapshot = args.Contains("--no-safety-snapshot");
        string? only = null;
        var onlyIndex = Array.IndexOf(args, "--only");
        if (onlyIndex >= 0 && onlyIndex + 1 < args.Length)
            only = args[onlyIndex + 1];

        var nonOptionArgs = args.Where(a => !a.StartsWith("-")).ToList();
        if (nonOptionArgs.Count < 2)
        {
            OutputHelper.WriteError("E_INVALID_ARGS", "Usage: subspace snapshot restore <machine> <snap> [--only rootfs|home] [--dry-run] [-y]",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineName = nonOptionArgs[0];
        var snapName = nonOptionArgs[1];

        var config = ConfigManager.LoadMachineConfig(machineName, uid);
        if (config == null)
        {
            OutputHelper.WriteError("E_MACHINE_NOT_FOUND", $"Machine '{machineName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        var currentState = Configuration.StateManager.GetState(machineName, uid);
        if (currentState == Models.MachineState.Running)
        {
            OutputHelper.WriteError("E_MACHINE_RUNNING", $"Machine '{machineName}' is running. Stop it before restore.",
                json: json);
            return ExitCodes.InvalidArguments;
        }

        var machineDir = Path.Combine(ConfigManager.GetMachinesPath(), $"u{uid}", machineName);
        var snapDir = Path.Combine(machineDir, "snapshots", snapName);
        if (!Directory.Exists(snapDir))
        {
            OutputHelper.WriteError("E_SNAPSHOT_NOT_FOUND", $"Snapshot '{snapName}' not found.", json: json);
            return ExitCodes.NotFound;
        }

        if (dryRun)
        {
            if (json)
            {
                OutputHelper.WriteJson(new
                {
                    schema = 1,
                    dry_run = true,
                    action = "restore",
                    machine = machineName,
                    snapshot = snapName,
                    only = only,
                    safety_snapshot = !noSafetySnapshot
                });
            }
            else
            {
                Console.WriteLine($"[DRY RUN] Would restore machine '{machineName}' to snapshot '{snapName}'");
                Console.WriteLine($"  Target: {(only ?? "rootfs+home")}");
                if (!noSafetySnapshot)
                    Console.WriteLine($"  Would create safety snapshot first");
            }
            return ExitCodes.Success;
        }

        if (!yes && !quiet)
        {
            Console.Write($"Restore machine '{machineName}' to snapshot '{snapName}'? [y/N] ");
            var response = Console.ReadLine();
            if (response?.ToLower() != "y" && response?.ToLower() != "yes")
            {
                Console.WriteLine("Cancelled.");
                return ExitCodes.Success;
            }
        }

        // Create safety snapshot
        if (!noSafetySnapshot)
        {
            var safetyName = $"pre-restore-{DateTime.Now:yyyyMMddHHmmss}";
            Console.Error.WriteLine($"Creating safety snapshot '{safetyName}'...");
            // Simulate safety snapshot creation
            var snapshotsDir = Path.Combine(machineDir, "snapshots");
            Directory.CreateDirectory(snapshotsDir);
            var safetyDir = Path.Combine(snapshotsDir, safetyName);
            Directory.CreateDirectory(safetyDir);
            Directory.CreateDirectory(Path.Combine(safetyDir, "rootfs"));
            Directory.CreateDirectory(Path.Combine(safetyDir, "home"));
            var safetyMeta = new Models.SnapshotMeta
            {
                Name = safetyName,
                CreatedAt = DateTime.Now,
                Label = $"Safety snapshot before restore to {snapName}"
            };
            File.WriteAllText(Path.Combine(safetyDir, "meta.json"),
                System.Text.Json.JsonSerializer.Serialize(safetyMeta,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }

        Console.WriteLine($"Restored machine '{machineName}' to snapshot '{snapName}'");
        Console.WriteLine("Note: Actual restore requires Linux with btrfs snapshots.");
        Console.WriteLine("This is a mock on Windows.");

        if (json)
        {
            OutputHelper.WriteJson(new
            {
                schema = 1,
                ok = true,
                machine = machineName,
                snapshot = snapName,
                restored = true
            });
        }

        return ExitCodes.Success;
    }
}

public class DoctorCommand : Command
{
    public override string Name => "doctor";
    public override string Description => "Check environment and diagnose issues";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var json = args.Contains("--json");

        if (json)
        {
            var result = new
            {
                os = Environment.OSVersion.ToString(),
                platform = Environment.OSVersion.Platform.ToString(),
                dotnet = Environment.Version.ToString(),
                subspace = "Windows mock implementation",
                warnings = new[]
                {
                    "Running on Windows: Linux container features are mocked",
                    "WSL2 is not available: actual nspawn containers cannot run",
                    "btrfs: not available on Windows"
                }
            };
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        Console.WriteLine("Subspace Doctor");
        Console.WriteLine("===============");
        Console.WriteLine();
        Console.WriteLine($"OS: {Environment.OSVersion}");
        Console.WriteLine($".NET: {Environment.Version}");
        Console.WriteLine($"Platform: {Environment.OSVersion.Platform}");
        Console.WriteLine();
        Console.WriteLine("Environment checks:");
        Console.WriteLine("  [WARN] Running on Windows - Linux container features are mocked");
        Console.WriteLine("  [WARN] WSL2 not available - actual nspawn containers cannot run");
        Console.WriteLine("  [WARN] btrfs not available on Windows");
        Console.WriteLine("  [OK] .NET runtime is available");
        Console.WriteLine("  [OK] File system access works");
        Console.WriteLine();
        Console.WriteLine("To use actual Subspace features, run on Linux with:");
        Console.WriteLine("  - kernel 6.7+");
        Console.WriteLine("  - systemd 255+");
        Console.WriteLine("  - btrfs filesystem");
        Console.WriteLine("  - systemd-nspawn");

        return await Task.FromResult(0);
    }
}

public class SetupCommand : Command
{
    public override string Name => "setup";
    public override string Description => "Initialize Subspace store";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        var check = args.Contains("--check");
        var uninstall = args.Contains("--uninstall");

        if (uninstall)
        {
            Console.WriteLine("Uninstalling Subspace...");
            var storePath = ConfigManager.GetStorePath();
            if (Directory.Exists(storePath))
            {
                Directory.Delete(storePath, true);
                Console.WriteLine("Store removed.");
            }
            return await Task.FromResult(0);
        }

        if (check)
        {
            var storePath = ConfigManager.GetStorePath();
            Console.WriteLine($"Store path: {storePath}");
            Console.WriteLine($"Store exists: {Directory.Exists(storePath)}");
            return await Task.FromResult(0);
        }

        Console.WriteLine("Setting up Subspace...");
        var machinesPath = ConfigManager.GetMachinesPath();
        var imagesPath = ConfigManager.GetImagesPath();
        Directory.CreateDirectory(machinesPath);
        Directory.CreateDirectory(imagesPath);
        Console.WriteLine($"Created store at: {ConfigManager.GetStorePath()}");
        Console.WriteLine($"  Machines: {machinesPath}");
        Console.WriteLine($"  Images: {imagesPath}");
        Console.WriteLine();
        Console.WriteLine("Note: On Windows, the store is a regular directory.");
        Console.WriteLine("On Linux, this would be a btrfs subvolume.");

        return await Task.FromResult(0);
    }
}

public class HelpCommand : Command
{
    public override string Name => "help";
    public override string Description => "Show help";

    public override async Task<int> ExecuteAsync(string[] args)
    {
        Console.WriteLine("Subspace - Linux container management (Windows mock)");
        Console.WriteLine();
        Console.WriteLine("Usage: subspace <command> [options]");
        Console.WriteLine();
        Console.WriteLine("Commands:");
        Console.WriteLine("  setup       Initialize Subspace store");
        Console.WriteLine("  new         Create a new machine");
        Console.WriteLine("  ls          List machines");
        Console.WriteLine("  info        Show machine information");
        Console.WriteLine("  start       Start a machine");
        Console.WriteLine("  stop        Stop a machine");
        Console.WriteLine("  restart     Restart a machine");
        Console.WriteLine("  run         Run a command in a machine");
        Console.WriteLine("  rm          Remove a machine");
        Console.WriteLine("  clone       Clone a machine");
        Console.WriteLine("  rename      Rename a machine");
        Console.WriteLine("  snapshot    Manage snapshots");
        Console.WriteLine("  image       Manage images");
        Console.WriteLine("  bind        Bind host path into machine");
        Console.WriteLine("  unbind      Remove bind from machine");
        Console.WriteLine("  device      Manage device classes");
        Console.WriteLine("  config      Get/set configuration");
        Console.WriteLine("  ps          List running sessions");
        Console.WriteLine("  kill        Kill a running session");
        Console.WriteLine("  logs        Show machine logs");
        Console.WriteLine("  ports       Show port forwarding");
        Console.WriteLine("  export      Export machine to archive");
        Console.WriteLine("  import      Import machine from archive");
        Console.WriteLine("  path        Convert paths host/guest");
        Console.WriteLine("  link        Create host-side entry points");
        Console.WriteLine("  unlink      Remove host-side entry points");
        Console.WriteLine("  launch      Launch GUI app in machine");
        Console.WriteLine("  use         Set default machine for directory");
        Console.WriteLine("  retained    Manage retained HOME directories");
        Console.WriteLine("  recipe      Manage provisioning recipes");
        Console.WriteLine("  completions Generate shell completions");
        Console.WriteLine("  doctor      Check environment");
        Console.WriteLine("  help        Show this help");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  subspace setup");
        Console.WriteLine("  subspace new dev ubuntu:24.04 --profile integrated");
        Console.WriteLine("  subspace ls");
        Console.WriteLine("  subspace start dev");
        Console.WriteLine("  subspace run dev -- bash");
        Console.WriteLine();
        Console.WriteLine("Note: This is a Windows mock implementation.");
        Console.WriteLine("Actual container features require Linux.");

        return await Task.FromResult(0);
    }
}
