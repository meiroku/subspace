namespace Subspace.Cli.Models;

public class Owner
{
    public int Uid { get; set; }
    public int Gid { get; set; }
    public string User { get; set; } = "";
}

public class ImageRef
{
    public string Name { get; set; } = "";
    public string Base { get; set; } = "";
}

public class NetworkConfig
{
    public NetworkMode Mode { get; set; } = NetworkMode.Pasta;
    public List<string> Expose { get; set; } = new();
    public List<string> HostAccess { get; set; } = new();
}

public class DevicesConfig
{
    public List<DeviceClass> Classes { get; set; } = new();
    public GpuDriverMode GpuDriver { get; set; } = GpuDriverMode.Auto;
}

public class ResourcesConfig
{
    public string MemoryMax { get; set; } = "75%";
    public string MemoryHigh { get; set; } = "90%";
    public string SwapMax { get; set; } = "0";
    public string Cpus { get; set; } = "all";
    public int CpuWeight { get; set; } = 100;
    public int TasksMax { get; set; } = 32768;
    public string ShmSize { get; set; } = "auto";
    public string DiskMax { get; set; } = "none";
    public int Rtprio { get; set; } = 0;
}

public class BindEntry
{
    public string Src { get; set; } = "";
    public string Dst { get; set; } = "";
    public bool Ro { get; set; } = false;
}

public class IntegrationConfig
{
    public WaylandMode Wayland { get; set; } = WaylandMode.SecurityContext;
    public bool X11 { get; set; } = true;
    public AudioMode Audio { get; set; } = AudioMode.Playback;
    public bool Portal { get; set; } = true;
    public bool ExportApps { get; set; } = true;
    public bool SshAgent { get; set; } = false;
    public List<string> GitCredential { get; set; } = new();
    public ImeMode Ime { get; set; } = ImeMode.Wayland;
    public List<string> UrlSchemes { get; set; } = new() { "http", "https", "mailto" };
}

public class EnvConfig
{
    public List<string> Pass { get; set; } = new();
    public Dictionary<string, string> Set { get; set; } = new();
}

public class LinkEntry
{
    public LinkKind Kind { get; set; } = LinkKind.Cmd;
    public string Name { get; set; } = "";
    public string Target { get; set; } = "";
}

public class GrantEntry
{
    public string Action { get; set; } = "";
    public string? Target { get; set; }
    public string By { get; set; } = "";
    public DateTime At { get; set; }
}

public class MachineConfig
{
    public int Schema { get; set; } = 1;
    public string Name { get; set; } = "";
    public Owner Owner { get; set; } = new();
    public MachineProfile Profile { get; set; }
    public AutostartMode Autostart { get; set; } = AutostartMode.Never;
    public AutoStopMode AutoStop { get; set; } = AutoStopMode.Never;
    public string AutoStopDuration { get; set; } = "";
    public ImageRef Image { get; set; } = new();
    public NetworkConfig Network { get; set; } = new();
    public DevicesConfig Devices { get; set; } = new();
    public ResourcesConfig Resources { get; set; } = new();
    public List<BindEntry> Bind { get; set; } = new();
    public IntegrationConfig Integration { get; set; } = new();
    public EnvConfig Env { get; set; } = new();
    public List<LinkEntry> Links { get; set; } = new();
    public List<GrantEntry> Grants { get; set; } = new();
}

public class SnapshotMeta
{
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string? Label { get; set; }
    public bool IncludesRootfs { get; set; } = true;
    public bool IncludesHome { get; set; } = true;
}

public class Machine
{
    public string Name { get; set; } = "";
    public int Uid { get; set; }
    public MachineState State { get; set; } = MachineState.Stopped;
    public MachineConfig Config { get; set; } = new();
    public string RootfsPath { get; set; } = "";
    public string HomePath { get; set; } = "";
    public List<SnapshotMeta> Snapshots { get; set; } = new();
    public DateTime? CreatedAt { get; set; }
    public DateTime? LastStartedAt { get; set; }
}

public class ImageInfo
{
    public string Name { get; set; } = "";
    public string Digest { get; set; } = "";
    public string Key { get; set; } = "";
    public bool IsUpstream { get; set; }
    public bool IsBase { get; set; }
    public long SizeBytes { get; set; }
    public DateTime? CreatedAt { get; set; }
}
