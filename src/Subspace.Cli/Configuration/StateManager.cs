using Subspace.Cli.Models;

namespace Subspace.Cli.Configuration;

/// <summary>
/// Manages machine runtime state (running/stopped) persisted to disk.
/// </summary>
public class StateManager
{
    private static string GetStateFilePath()
    {
        var storePath = ConfigManager.GetStorePath();
        var stateDir = Path.Combine(storePath, "state");
        Directory.CreateDirectory(stateDir);
        return Path.Combine(stateDir, "machines.json");
    }

    private static Dictionary<string, MachineStateInfo> LoadStates()
    {
        var path = GetStateFilePath();
        if (!File.Exists(path))
            return new Dictionary<string, MachineStateInfo>();

        try
        {
            var json = File.ReadAllText(path);
            return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, MachineStateInfo>>(json)
                   ?? new Dictionary<string, MachineStateInfo>();
        }
        catch
        {
            return new Dictionary<string, MachineStateInfo>();
        }
    }

    private static void SaveStates(Dictionary<string, MachineStateInfo> states)
    {
        var path = GetStateFilePath();
        var json = System.Text.Json.JsonSerializer.Serialize(states, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }

    public static MachineState GetState(string machineName, int uid)
    {
        var states = LoadStates();
        var key = $"u{uid}/{machineName}";
        if (states.TryGetValue(key, out var info))
            return info.State;
        return MachineState.Stopped;
    }

    public static void SetState(string machineName, int uid, MachineState state)
    {
        var states = LoadStates();
        var key = $"u{uid}/{machineName}";
        if (!states.ContainsKey(key))
            states[key] = new MachineStateInfo();
        states[key].State = state;
        states[key].UpdatedAt = DateTime.Now;
        SaveStates(states);
    }

    public static DateTime? GetLastStartedAt(string machineName, int uid)
    {
        var states = LoadStates();
        var key = $"u{uid}/{machineName}";
        if (states.TryGetValue(key, out var info))
            return info.LastStartedAt;
        return null;
    }

    public static void SetLastStartedAt(string machineName, int uid, DateTime time)
    {
        var states = LoadStates();
        var key = $"u{uid}/{machineName}";
        if (!states.ContainsKey(key))
            states[key] = new MachineStateInfo();
        states[key].LastStartedAt = time;
        SaveStates(states);
    }

    public static void RemoveState(string machineName, int uid)
    {
        var states = LoadStates();
        var key = $"u{uid}/{machineName}";
        states.Remove(key);
        SaveStates(states);
    }

    public class MachineStateInfo
    {
        public MachineState State { get; set; } = MachineState.Stopped;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        public DateTime? LastStartedAt { get; set; }
    }
}
