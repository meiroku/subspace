using System.Text.Json;

namespace Subspace.Cli.Commands;

/// <summary>
/// Helper for output formatting: JSON output, error messages per spec §7.6
/// </summary>
public static class OutputHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static void WriteJson(object data)
    {
        Console.WriteLine(JsonSerializer.Serialize(data, JsonOptions));
    }

    public static void WriteError(string code, string message, string? target = null,
        string? cause = null, string? remedy = null, bool retryable = false, bool json = false)
    {
        if (json)
        {
            var error = new
            {
                ok = false,
                error = new
                {
                    code,
                    message,
                    target,
                    cause,
                    remedy,
                    retryable
                }
            };
            WriteJson(error);
            return;
        }

        Console.Error.WriteLine($"subspace: error[{code}]: {message}");
        if (target != null)
            Console.Error.WriteLine($"  対象:     {target}");
        if (cause != null)
            Console.Error.WriteLine($"  原因:     {cause}");
        if (remedy != null)
            Console.Error.WriteLine($"  対処:     {remedy}");
        if (retryable)
            Console.Error.WriteLine($"  再試行:   可");
    }

    public static void WriteSuccess(string message, bool json = false, object? data = null)
    {
        if (json)
        {
            var result = new
            {
                ok = true,
                message,
                data
            };
            WriteJson(result);
            return;
        }
        Console.WriteLine(message);
    }
}

/// <summary>
/// Exit codes per spec §7.6
/// </summary>
public static class ExitCodes
{
    public const int Success = 0;
    public const int PartialFailure = 1;
    public const int InvalidArguments = 2;
    public const int AuthorizationRequired = 3;
    public const int NotFound = 4;
    public const int EnvironmentInsufficient = 5;
    public const int StorageFull = 6;
    public const int NotExecutable = 126;
    public const int NotFoundCommand = 127;
    public const int SubspaceError = 125;
    public const int Interrupted = 130;
}
