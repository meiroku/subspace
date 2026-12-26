using Subspace.Cli.Configuration;

namespace Subspace.Cli.Commands;

/// <summary>
/// Resolves machine names according to the spec:
/// 1. Explicit argument (--machine)
/// 2. SUBSPACE_MACHINE environment variable
/// 3. .subspace file in current directory (if trusted)
/// 4. default_machine from config.toml
/// </summary>
public static class MachineResolver
{
    public static string? ResolveMachine(string? explicitName = null, bool quiet = false)
    {
        // 1. Explicit argument
        if (!string.IsNullOrWhiteSpace(explicitName))
            return explicitName;

        // 2. Environment variable
        var envMachine = Environment.GetEnvironmentVariable("SUBSPACE_MACHINE");
        if (!string.IsNullOrWhiteSpace(envMachine))
        {
            if (!quiet)
                Console.Error.WriteLine($"machine: {envMachine} (SUBSPACE_MACHINE)");
            return envMachine;
        }

        // 3. .subspace file in current directory
        var cwd = Directory.GetCurrentDirectory();
        var subspaceFile = Path.Combine(cwd, ".subspace");
        if (File.Exists(subspaceFile))
        {
            // Check if directory is trusted
            var trusted = ConfigManager.LoadTrustedDirs();
            if (trusted.Contains(cwd))
            {
                try
                {
                    var content = File.ReadAllText(subspaceFile).Trim();
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        if (!quiet)
                            Console.Error.WriteLine($"machine: {content} (.subspace)");
                        return content;
                    }
                }
                catch
                {
                    // Ignore read errors
                }
            }
            else if (!quiet)
            {
                Console.Error.WriteLine($"warning: .subspace file in '{cwd}' is not trusted. Use 'subspace use <machine>' to trust it.");
            }
        }

        // 4. default_machine from config
        var userConfig = ConfigManager.LoadUserConfig();
        if (!string.IsNullOrWhiteSpace(userConfig.DefaultMachine))
        {
            if (!quiet)
                Console.Error.WriteLine($"machine: {userConfig.DefaultMachine} (default_machine)");
            return userConfig.DefaultMachine;
        }

        return null;
    }

    public static bool IsReservedWord(string word)
    {
        var reservedWords = new HashSet<string>
        {
            "setup", "doctor", "info", "new", "start", "stop", "restart", "rm", "rename",
            "clone", "use", "snapshot", "export", "import", "run", "launch", "ps", "kill",
            "logs", "ports", "bind", "unbind", "device", "link", "unlink", "path",
            "ls", "image", "retained", "recipe", "config", "completions", "help",
            // Reserved for future use
            "build", "up", "down", "exec", "shell", "attach", "inspect", "top", "stats",
            "cp", "update", "upgrade", "version", "list", "create", "delete", "remove",
            "status", "push", "pull", "tag", "login", "logout"
        };
        return reservedWords.Contains(word.ToLower());
    }

    public static bool IsValidMachineName(string name)
    {
        // Machine names must match [a-z][a-z0-9-]{0,31}
        if (string.IsNullOrWhiteSpace(name) || name.Length > 32)
            return false;
        if (!char.IsLower(name[0]))
            return false;
        foreach (var c in name)
        {
            if (!char.IsLower(c) && !char.IsDigit(c) && c != '-')
                return false;
        }
        return true;
    }
}
