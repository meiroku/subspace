using System.Text.Json;
using Subspace.Cli.Models;

namespace Subspace.Cli.Configuration;

/// <summary>
/// Configuration manager that uses TOML format as specified in Subspace.md.
/// Maintains backward compatibility with JSON format.
/// </summary>
public class ConfigManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // Use TOML paths
    public static string GetUserConfigPath() => TomlConfigManager.GetUserConfigPath();
    public static string GetTrustedPath() => TomlConfigManager.GetTrustedPath();
    public static string GetStorePath() => TomlConfigManager.GetStorePath();
    public static string GetMachinesPath() => TomlConfigManager.GetMachinesPath();
    public static string GetImagesPath() => TomlConfigManager.GetImagesPath();

    public static UserConfig LoadUserConfig()
    {
        var tomlConfig = TomlConfigManager.LoadUserConfig();
        return new UserConfig
        {
            DefaultMachine = tomlConfig.DefaultMachine,
            DefaultProfile = tomlConfig.DefaultProfile,
            LocalePolicy = tomlConfig.LocalePolicy,
            Ui = new UiConfig
            {
                Color = tomlConfig.UiColor,
                Progress = tomlConfig.UiProgress
            }
        };
    }

    public static void SaveUserConfig(UserConfig config)
    {
        var tomlConfig = new TomlUserConfig
        {
            DefaultMachine = config.DefaultMachine,
            DefaultProfile = config.DefaultProfile,
            LocalePolicy = config.LocalePolicy,
            UiColor = config.Ui.Color,
            UiProgress = config.Ui.Progress
        };
        TomlConfigManager.SaveUserConfig(tomlConfig);
    }

    public static HashSet<string> LoadTrustedDirs() => TomlConfigManager.LoadTrustedDirs();

    public static void SaveTrustedDirs(HashSet<string> dirs) => TomlConfigManager.SaveTrustedDirs(dirs);

    public static string GetMachineConfigPath(string machineName, int uid)
    {
        return TomlConfigManager.GetMachineConfigPath(machineName, uid);
    }

    public static MachineConfig? LoadMachineConfig(string machineName, int uid)
    {
        // Delegate to TomlConfigManager which handles both TOML and JSON fallback
        return TomlConfigManager.LoadMachineConfig(machineName, uid);
    }

    public static void SaveMachineConfig(MachineConfig config, int uid)
    {
        // Save as TOML (primary format)
        TomlConfigManager.SaveMachineConfig(config, uid);

        // Also save as JSON for backward compatibility
        var jsonPath = Path.Combine(Path.GetDirectoryName(TomlConfigManager.GetMachineConfigPath(config.Name, uid))!, "machine.json");
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(jsonPath, json);
    }

    public static List<string> GetMachineNames(int uid) => TomlConfigManager.GetMachineNames(uid);

    public static string GetCurrentUserName()
    {
        return Environment.UserName;
    }

    public static int GetCurrentUid()
    {
        // On Windows, we don't have Unix UIDs. Use a stable hash of the username.
        var name = GetCurrentUserName();
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(name));
        var value = BitConverter.ToInt32(hash, 0);
        return Math.Abs(value % 10000) + 1000;
    }
}

public class UserConfig
{
    public string DefaultMachine { get; set; } = "";
    public string DefaultProfile { get; set; } = "";
    public string LocalePolicy { get; set; } = "host";
    public UiConfig Ui { get; set; } = new();
}

public class UiConfig
{
    public string Color { get; set; } = "auto";
    public string Progress { get; set; } = "auto";
}
