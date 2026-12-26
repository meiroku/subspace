namespace Subspace.Cli.Models;

public enum MachineProfile
{
    Integrated,
    Isolated
}

public enum MachineState
{
    Stopped,
    Preparing,
    Starting,
    Running,
    Stopping,
    Failed
}

public enum NetworkMode
{
    Pasta,
    Host
}

public enum DeviceClass
{
    Gpu,
    Fuse,
    Kvm,
    Input,
    Uinput,
    Usb
}

public enum WaylandMode
{
    SecurityContext,
    Direct,
    Off
}

public enum AudioMode
{
    Off,
    Playback,
    Full
}

public enum AutostartMode
{
    Never,
    Login
}

public enum AutoStopMode
{
    Never,
    Idle
}

public enum ImeMode
{
    Wayland,
    Fcitx5,
    Ibus,
    Off
}

public enum GpuDriverMode
{
    Auto,
    Guest,
    HostCdi
}

public enum LinkKind
{
    Cmd,
    Handler
}

public enum ExitCode
{
    Success = 0,
    PartialFailure = 1,
    InvalidArguments = 2,
    AuthorizationRequired = 3,
    NotFound = 4,
    EnvironmentInsufficient = 5,
    StorageFull = 6,
    InternalError = 125,
    Interrupted = 130
}
