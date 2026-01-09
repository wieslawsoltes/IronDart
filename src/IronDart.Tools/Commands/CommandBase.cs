// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Tools.Commands;

/// <summary>
/// Base class for CLI commands.
/// </summary>
public abstract class CommandBase
{
    /// <summary>
    /// Gets the command name.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// Gets the command description.
    /// </summary>
    public abstract string Description { get; }

    /// <summary>
    /// Gets the command usage string.
    /// </summary>
    public abstract string Usage { get; }

    /// <summary>
    /// Executes the command.
    /// </summary>
    /// <param name="args">Command arguments.</param>
    /// <returns>Exit code.</returns>
    public abstract int Execute(string[] args);

    /// <summary>
    /// Prints help for this command.
    /// </summary>
    public virtual void PrintHelp()
    {
        Console.WriteLine($"Usage: irondart {Usage}");
        Console.WriteLine();
        Console.WriteLine(Description);
    }

    /// <summary>
    /// Writes an error message to stderr.
    /// </summary>
    protected void WriteError(string message)
    {
        Console.Error.WriteLine($"Error: {message}");
    }

    /// <summary>
    /// Writes an info message to stdout.
    /// </summary>
    protected void WriteInfo(string message)
    {
        Console.WriteLine(message);
    }

    /// <summary>
    /// Writes a success message to stdout.
    /// </summary>
    protected void WriteSuccess(string message)
    {
        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(message);
        Console.ForegroundColor = originalColor;
    }

    /// <summary>
    /// Writes a warning message to stdout.
    /// </summary>
    protected void WriteWarning(string message)
    {
        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"Warning: {message}");
        Console.ForegroundColor = originalColor;
    }

    /// <summary>
    /// Parses command-line options into a dictionary.
    /// </summary>
    protected Dictionary<string, string?> ParseOptions(string[] args, out List<string> positionalArgs)
    {
        var options = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        positionalArgs = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i];

            if (arg.StartsWith("--"))
            {
                var key = arg[2..];
                var eqIndex = key.IndexOf('=');
                if (eqIndex >= 0)
                {
                    options[key[..eqIndex]] = key[(eqIndex + 1)..];
                }
                else if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                {
                    options[key] = args[++i];
                }
                else
                {
                    options[key] = null;
                }
            }
            else if (arg.StartsWith("-") && arg.Length == 2)
            {
                var key = arg[1..];
                if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                {
                    options[key] = args[++i];
                }
                else
                {
                    options[key] = null;
                }
            }
            else
            {
                positionalArgs.Add(arg);
            }
        }

        return options;
    }

    /// <summary>
    /// Gets an option value with a default.
    /// </summary>
    protected string GetOption(Dictionary<string, string?> options, string key, string defaultValue)
    {
        return options.TryGetValue(key, out var value) && value != null ? value : defaultValue;
    }

    /// <summary>
    /// Checks if a flag is set.
    /// </summary>
    protected bool HasFlag(Dictionary<string, string?> options, params string[] keys)
    {
        return keys.Any(k => options.ContainsKey(k));
    }
}
