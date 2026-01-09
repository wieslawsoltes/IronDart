// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Tools.Packages;

namespace IronDart.Tools.Commands;

/// <summary>
/// Command for package management (pub) operations.
/// </summary>
public class PubCommand : CommandBase
{
    public override string Name => "pub";
    public override string Description => "Manage Dart packages";
    public override string Usage => "pub <command> [arguments]";

    public override int Execute(string[] args)
    {
        var options = ParseOptions(args, out var positionalArgs);

        if (HasFlag(options, "help", "h") || positionalArgs.Count == 0)
        {
            PrintUsage();
            return 0;
        }

        var subcommand = positionalArgs[0];
        var subArgs = args.Skip(1).ToArray();

        return subcommand switch
        {
            "get" => GetAsync(options, positionalArgs.Skip(1).ToList()).GetAwaiter().GetResult(),
            "upgrade" => UpgradeAsync(options, positionalArgs.Skip(1).ToList()).GetAwaiter().GetResult(),
            "add" => AddAsync(options, positionalArgs.Skip(1).ToList()).GetAwaiter().GetResult(),
            "remove" => RemoveAsync(options, positionalArgs.Skip(1).ToList()).GetAwaiter().GetResult(),
            "deps" => DepsAsync(options, positionalArgs.Skip(1).ToList()),
            "cache" => CacheAsync(positionalArgs.Skip(1).ToList()),
            "publish" => PublishAsync(options, positionalArgs.Skip(1).ToList()),
            "search" => SearchAsync(positionalArgs.Skip(1).ToList()).GetAwaiter().GetResult(),
            _ => UnknownSubcommand(subcommand)
        };
    }

    private void PrintUsage()
    {
        Console.WriteLine("Usage: irondart pub <command> [arguments]");
        Console.WriteLine();
        Console.WriteLine("Available commands:");
        Console.WriteLine("  get              Get packages in the current package.");
        Console.WriteLine("  upgrade          Upgrade packages to latest versions.");
        Console.WriteLine("  add <package>    Add a package to pubspec.yaml.");
        Console.WriteLine("  remove <package> Remove a package from pubspec.yaml.");
        Console.WriteLine("  deps             Print package dependencies.");
        Console.WriteLine("  cache            Manage the pub package cache.");
        Console.WriteLine("  publish          Publish a package to pub.dev.");
        Console.WriteLine("  search <query>   Search for packages on pub.dev.");
        Console.WriteLine();
        Console.WriteLine("Run 'irondart pub <command> --help' for more information.");
    }

    private int UnknownSubcommand(string subcommand)
    {
        WriteError($"Unknown subcommand: {subcommand}");
        Console.WriteLine("Run 'irondart pub --help' for available commands.");
        return 1;
    }

    private async Task<int> GetAsync(Dictionary<string, string?> options, List<string> args)
    {
        var directory = GetOption(options, "directory", Directory.GetCurrentDirectory());
        var offline = HasFlag(options, "offline");
        var dryRun = HasFlag(options, "dry-run");

        Console.WriteLine("Resolving dependencies...");

        var pubspec = PubSpec.LoadFromDirectory(directory);
        if (pubspec == null)
        {
            WriteError("No pubspec.yaml found in the current directory.");
            return 1;
        }

        using var pubClient = new PubDevClient();
        var cache = new PackageCache();
        var resolver = new PackageResolver(pubClient, cache);

        try
        {
            var resolution = await resolver.ResolveAsync(pubspec);

            if (!resolution.Success)
            {
                foreach (var error in resolution.Errors)
                {
                    WriteError(error);
                }
                return 1;
            }

            // Display resolved packages
            Console.WriteLine();
            foreach (var package in resolution.Packages.Values.OrderBy(p => p.Name))
            {
                var prefix = package.IsDevDependency ? "  " : "+ ";
                Console.WriteLine($"{prefix}{package.Name} {package.Version}");
            }

            if (!dryRun)
            {
                // Save lock file
                var lockFile = LockFile.FromResolution(resolution, pubspec);
                lockFile.SaveToDirectory(directory);
                Console.WriteLine();
                WriteSuccess("Got dependencies!");
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine("Dry run - no changes made.");
            }

            return 0;
        }
        catch (Exception ex)
        {
            WriteError($"Failed to resolve dependencies: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> UpgradeAsync(Dictionary<string, string?> options, List<string> args)
    {
        var directory = GetOption(options, "directory", Directory.GetCurrentDirectory());
        var majorVersions = HasFlag(options, "major-versions");

        Console.WriteLine("Upgrading dependencies...");

        var pubspec = PubSpec.LoadFromDirectory(directory);
        if (pubspec == null)
        {
            WriteError("No pubspec.yaml found in the current directory.");
            return 1;
        }

        using var pubClient = new PubDevClient();
        var cache = new PackageCache();
        var resolver = new PackageResolver(pubClient, cache);

        try
        {
            var resolution = await resolver.ResolveAsync(pubspec);

            if (!resolution.Success)
            {
                foreach (var error in resolution.Errors)
                {
                    WriteError(error);
                }
                return 1;
            }

            // Save updated lock file
            var lockFile = LockFile.FromResolution(resolution, pubspec);
            lockFile.SaveToDirectory(directory);

            WriteSuccess("Dependencies upgraded!");
            return 0;
        }
        catch (Exception ex)
        {
            WriteError($"Failed to upgrade dependencies: {ex.Message}");
            return 1;
        }
    }

    private async Task<int> AddAsync(Dictionary<string, string?> options, List<string> args)
    {
        if (args.Count == 0)
        {
            WriteError("Please specify a package to add.");
            Console.WriteLine("Usage: irondart pub add <package> [--dev]");
            return 1;
        }

        var packageSpec = args[0];
        var isDev = HasFlag(options, "dev", "d");
        var directory = GetOption(options, "directory", Directory.GetCurrentDirectory());

        // Parse package name and version
        var parts = packageSpec.Split(':');
        var packageName = parts[0];
        var versionConstraint = parts.Length > 1 ? parts[1] : null;

        var pubspec = PubSpec.LoadFromDirectory(directory);
        if (pubspec == null)
        {
            WriteError("No pubspec.yaml found in the current directory.");
            return 1;
        }

        // Get latest version if not specified
        if (string.IsNullOrEmpty(versionConstraint))
        {
            using var pubClient = new PubDevClient();
            var latestVersion = await pubClient.GetLatestVersionAsync(packageName);
            if (latestVersion == null)
            {
                WriteError($"Package '{packageName}' not found on pub.dev.");
                return 1;
            }
            versionConstraint = $"^{latestVersion}";
        }

        // Add to appropriate section
        if (isDev)
        {
            pubspec.DevDependencies[packageName] = versionConstraint;
        }
        else
        {
            pubspec.Dependencies[packageName] = versionConstraint;
        }

        // Save pubspec
        pubspec.Save(Path.Combine(directory, "pubspec.yaml"));

        WriteSuccess($"Added {packageName} {versionConstraint} to {(isDev ? "dev_dependencies" : "dependencies")}.");

        // Run get to update lock file
        return await GetAsync(options, new List<string>());
    }

    private async Task<int> RemoveAsync(Dictionary<string, string?> options, List<string> args)
    {
        if (args.Count == 0)
        {
            WriteError("Please specify a package to remove.");
            Console.WriteLine("Usage: irondart pub remove <package>");
            return 1;
        }

        var packageName = args[0];
        var directory = GetOption(options, "directory", Directory.GetCurrentDirectory());

        var pubspec = PubSpec.LoadFromDirectory(directory);
        if (pubspec == null)
        {
            WriteError("No pubspec.yaml found in the current directory.");
            return 1;
        }

        var removed = false;
        if (pubspec.Dependencies.Remove(packageName))
        {
            removed = true;
        }
        if (pubspec.DevDependencies.Remove(packageName))
        {
            removed = true;
        }

        if (!removed)
        {
            WriteError($"Package '{packageName}' is not a dependency.");
            return 1;
        }

        // Save pubspec
        pubspec.Save(Path.Combine(directory, "pubspec.yaml"));

        WriteSuccess($"Removed {packageName}.");

        // Run get to update lock file
        return await GetAsync(options, new List<string>());
    }

    private int DepsAsync(Dictionary<string, string?> options, List<string> args)
    {
        var directory = GetOption(options, "directory", Directory.GetCurrentDirectory());
        var style = GetOption(options, "style", "tree");

        var pubspec = PubSpec.LoadFromDirectory(directory);
        if (pubspec == null)
        {
            WriteError("No pubspec.yaml found in the current directory.");
            return 1;
        }

        var lockFile = LockFile.LoadFromDirectory(directory);

        Console.WriteLine($"Dependencies of {pubspec.Name}:");
        Console.WriteLine();

        if (pubspec.Dependencies.Count > 0)
        {
            Console.WriteLine("dependencies:");
            foreach (var dep in pubspec.Dependencies)
            {
                var version = lockFile?.Packages.TryGetValue(dep.Key, out var locked) == true
                    ? locked.Version
                    : dep.Value?.ToString();
                Console.WriteLine($"  {dep.Key}: {version}");
            }
        }

        if (pubspec.DevDependencies.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("dev_dependencies:");
            foreach (var dep in pubspec.DevDependencies)
            {
                var version = lockFile?.Packages.TryGetValue(dep.Key, out var locked) == true
                    ? locked.Version
                    : dep.Value?.ToString();
                Console.WriteLine($"  {dep.Key}: {version}");
            }
        }

        if (lockFile != null)
        {
            var transitive = lockFile.Packages.Values
                .Where(p => !pubspec.Dependencies.ContainsKey(p.Name) &&
                           !pubspec.DevDependencies.ContainsKey(p.Name))
                .ToList();

            if (transitive.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine("transitive dependencies:");
                foreach (var dep in transitive)
                {
                    Console.WriteLine($"  {dep.Name}: {dep.Version}");
                }
            }
        }

        return 0;
    }

    private int CacheAsync(List<string> args)
    {
        if (args.Count == 0)
        {
            Console.WriteLine("Usage: irondart pub cache <command>");
            Console.WriteLine();
            Console.WriteLine("Commands:");
            Console.WriteLine("  list    List cached packages.");
            Console.WriteLine("  clean   Clear the pub cache.");
            Console.WriteLine("  repair  Reinstall cached packages.");
            return 0;
        }

        var cache = new PackageCache();
        var subcommand = args[0];

        switch (subcommand)
        {
            case "list":
                Console.WriteLine($"Cache directory: {cache.CacheDirectory}");
                Console.WriteLine($"Total size: {cache.GetFormattedCacheSize()}");
                Console.WriteLine();

                var packages = cache.GetCachedPackages().ToList();
                if (packages.Count == 0)
                {
                    Console.WriteLine("No cached packages.");
                }
                else
                {
                    foreach (var group in packages.GroupBy(p => p.Name).OrderBy(g => g.Key))
                    {
                        var versions = string.Join(", ", group.Select(p => p.Version));
                        Console.WriteLine($"  {group.Key}: {versions}");
                    }
                }
                break;

            case "clean":
                Console.Write("Are you sure you want to clear the pub cache? [y/N] ");
                var response = Console.ReadLine();
                if (response?.ToLowerInvariant() == "y")
                {
                    cache.ClearCache();
                    WriteSuccess("Cache cleared.");
                }
                break;

            case "repair":
                Console.WriteLine("Repairing pub cache...");
                // TODO: Implement cache repair
                WriteWarning("Cache repair not yet implemented.");
                break;

            default:
                WriteError($"Unknown cache command: {subcommand}");
                return 1;
        }

        return 0;
    }

    private int PublishAsync(Dictionary<string, string?> options, List<string> args)
    {
        var dryRun = HasFlag(options, "dry-run", "n");
        var force = HasFlag(options, "force", "f");
        var directory = GetOption(options, "directory", Directory.GetCurrentDirectory());

        var pubspec = PubSpec.LoadFromDirectory(directory);
        if (pubspec == null)
        {
            WriteError("No pubspec.yaml found in the current directory.");
            return 1;
        }

        Console.WriteLine($"Publishing {pubspec.Name} {pubspec.Version}...");
        Console.WriteLine();

        // Validate package
        var errors = ValidateForPublishing(pubspec, directory);
        if (errors.Count > 0)
        {
            WriteError("Package validation failed:");
            foreach (var error in errors)
            {
                Console.WriteLine($"  • {error}");
            }
            return 1;
        }

        if (dryRun)
        {
            Console.WriteLine("Dry run - package not published.");
            WriteSuccess("Package is valid for publishing.");
            return 0;
        }

        // TODO: Implement actual publishing to pub.dev
        WriteWarning("Publishing to pub.dev is not yet implemented.");
        Console.WriteLine("Use 'dart pub publish' to publish your package.");

        return 0;
    }

    private async Task<int> SearchAsync(List<string> args)
    {
        if (args.Count == 0)
        {
            WriteError("Please specify a search query.");
            Console.WriteLine("Usage: irondart pub search <query>");
            return 1;
        }

        var query = string.Join(" ", args);
        Console.WriteLine($"Searching for \"{query}\"...");
        Console.WriteLine();

        using var pubClient = new PubDevClient();
        var results = await pubClient.SearchPackagesAsync(query);

        if (results.Packages == null || results.Packages.Count == 0)
        {
            Console.WriteLine("No packages found.");
            return 0;
        }

        foreach (var package in results.Packages)
        {
            if (package.Package != null)
            {
                var info = await pubClient.GetPackageInfoAsync(package.Package);
                var version = info?.Latest?.Version ?? "?";
                Console.WriteLine($"  {package.Package} ({version})");
            }
        }

        return 0;
    }

    private List<string> ValidateForPublishing(PubSpec pubspec, string directory)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(pubspec.Name))
        {
            errors.Add("Package name is required.");
        }

        if (string.IsNullOrWhiteSpace(pubspec.Version))
        {
            errors.Add("Package version is required.");
        }

        if (string.IsNullOrWhiteSpace(pubspec.Description))
        {
            errors.Add("Package description is required.");
        }

        var licensePath = Path.Combine(directory, "LICENSE");
        if (!File.Exists(licensePath))
        {
            errors.Add("LICENSE file is required.");
        }

        var changelogPath = Path.Combine(directory, "CHANGELOG.md");
        if (!File.Exists(changelogPath))
        {
            errors.Add("CHANGELOG.md is recommended.");
        }

        var readmePath = Path.Combine(directory, "README.md");
        if (!File.Exists(readmePath))
        {
            errors.Add("README.md is required.");
        }

        return errors;
    }
}
