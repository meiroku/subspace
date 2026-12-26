namespace Subspace.Cli.Commands;

public abstract class Command
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract Task<int> ExecuteAsync(string[] args);

    protected void WriteError(string message)
    {
        Console.Error.WriteLine($"subspace: error: {message}");
    }

    protected void WriteInfo(string message)
    {
        Console.Error.WriteLine(message);
    }

    protected void WriteOutput(string message)
    {
        Console.WriteLine(message);
    }
}

public class CommandRegistry
{
    private readonly Dictionary<string, Command> _commands = new();

    public void Register(Command command)
    {
        _commands[command.Name] = command;
    }

    public Command? GetCommand(string name)
    {
        return _commands.TryGetValue(name, out var cmd) ? cmd : null;
    }

    public IEnumerable<Command> GetAllCommands() => _commands.Values;

    public IEnumerable<string> GetCommandNames() => _commands.Keys;
}
