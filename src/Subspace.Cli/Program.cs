using Subspace.Cli.Commands;

var registry = new CommandRegistry();

// Register all commands
registry.Register(new SetupCommand());
registry.Register(new NewCommand());
registry.Register(new LsCommand());
registry.Register(new InfoCommand());
registry.Register(new StartCommand());
registry.Register(new StopCommand());
registry.Register(new RestartCommand());
registry.Register(new RunCommand());
registry.Register(new RmCommand());
registry.Register(new SnapshotCommand());
registry.Register(new DoctorCommand());
registry.Register(new HelpCommand());
registry.Register(new ImageCommand());
registry.Register(new BindCommand());
registry.Register(new UnbindCommand());
registry.Register(new DeviceCommand());
registry.Register(new ConfigCommand());
registry.Register(new CloneCommand());
registry.Register(new RenameCommand());
registry.Register(new PsCommand());
registry.Register(new KillCommand());
registry.Register(new LogsCommand());
registry.Register(new PortsCommand());
registry.Register(new ExportCommand());
registry.Register(new ImportCommand());
registry.Register(new PathCommand());
registry.Register(new LinkCommand());
registry.Register(new UnlinkCommand());
registry.Register(new LaunchCommand());
registry.Register(new UseCommand());
registry.Register(new RetainedCommand());
registry.Register(new RecipeCommand());
registry.Register(new CompletionsCommand());

var cmdArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();

if (cmdArgs.Length == 0)
{
    var help = registry.GetCommand("help");
    return await help!.ExecuteAsync(Array.Empty<string>());
}

var commandName = cmdArgs[0];

// Check if first arg is a reserved word (command) or a machine name (abbreviated run)
if (!MachineResolver.IsReservedWord(commandName) && !commandName.StartsWith("-"))
{
    // Abbreviated form: subspace <machine> [--] [<cmd>...]
    // Redirect to run command
    var runCommand = registry.GetCommand("run");
    return await runCommand!.ExecuteAsync(cmdArgs);
}

var commandArgs = cmdArgs.Skip(1).ToArray();

// Handle --help flag
if (commandArgs.Contains("--help") || commandArgs.Contains("-h"))
{
    Console.WriteLine($"Usage: subspace {commandName} [options]");
    Console.WriteLine();
    var cmd = registry.GetCommand(commandName);
    if (cmd != null)
    {
        Console.WriteLine(cmd.Description);
    }
    return 0;
}

var command = registry.GetCommand(commandName);
if (command == null)
{
    Console.Error.WriteLine($"subspace: error: unknown command '{commandName}'");
    Console.Error.WriteLine("Run 'subspace help' for available commands.");
    return (int)Subspace.Cli.Models.ExitCode.InvalidArguments;
}

return await command.ExecuteAsync(commandArgs);
