using SGP;

if (args.Length == 0)
{
    if (Console.IsInputRedirected || Console.IsOutputRedirected)
    {
        Console.Error.WriteLine(Command.Usage);

        return 2;
    }

    // The form only collects the options; the command then runs through the same code as the command line.
    return Form.Ask() is not { } chosen ? 0 : Run(chosen);
}

if (args[0] is "-h" or "--help" or "help")
{
    Console.WriteLine(Command.Usage);

    return 0;
}

var (command, error) = Command.Parse(args);

if (command is null)
{
    Console.Error.WriteLine($"{error}\n\n{Command.Usage}");

    return 2;
}

return Run(command);

static int Run(Command command)
{
    using var cancel = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cancel.Cancel();
    };

    try
    {
        return command switch
        {
            Command.Worker worker => Execution.Worker(worker, Console.Out),
            Command.Solve solve => Execution.Solve(solve, Console.Out, cancel.Token),
            Command.Capacity capacity => Execution.Capacity(capacity, Console.Out, cancel.Token),
            _ => 2
        };
    }
    catch (OperationCanceledException)
    {
        return 130;
    }
    catch (InvalidOperationException e)
    {
        Console.Error.WriteLine(e.Message);

        return 1;
    }
}