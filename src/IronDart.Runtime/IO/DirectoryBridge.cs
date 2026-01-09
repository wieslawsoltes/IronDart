// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Runtime.IO;

/// <summary>
/// Native bridges for dart:io directory operations.
/// </summary>
public static class DirectoryBridge
{
    #region Directory Existence

    /// <summary>
    /// Checks if a directory exists.
    /// </summary>
    public static bool Exists(string path) => Directory.Exists(path);

    #endregion

    #region Directory Creation

    /// <summary>
    /// Creates a directory.
    /// </summary>
    public static void Create(string path, bool recursive = false)
    {
        if (recursive)
        {
            Directory.CreateDirectory(path);
        }
        else
        {
            var parent = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
            {
                throw new DirectoryNotFoundException($"Parent directory does not exist: {parent}");
            }
            Directory.CreateDirectory(path);
        }
    }

    /// <summary>
    /// Creates a directory asynchronously.
    /// </summary>
    public static Task CreateAsync(string path, bool recursive = false)
    {
        Create(path, recursive);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates a temporary directory.
    /// </summary>
    public static string CreateTemp(string? prefix = null)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), prefix ?? "dart_");
        var uniquePath = tempPath + Guid.NewGuid().ToString("N")[..8];
        Directory.CreateDirectory(uniquePath);
        return uniquePath;
    }

    /// <summary>
    /// Creates a temporary directory asynchronously.
    /// </summary>
    public static Task<string> CreateTempAsync(string? prefix = null)
    {
        return Task.FromResult(CreateTemp(prefix));
    }

    #endregion

    #region Directory Deletion

    /// <summary>
    /// Deletes a directory.
    /// </summary>
    public static void Delete(string path, bool recursive = false)
    {
        Directory.Delete(path, recursive);
    }

    /// <summary>
    /// Deletes a directory asynchronously.
    /// </summary>
    public static Task DeleteAsync(string path, bool recursive = false)
    {
        Delete(path, recursive);
        return Task.CompletedTask;
    }

    #endregion

    #region Directory Listing

    /// <summary>
    /// Lists all entries in a directory.
    /// </summary>
    public static IEnumerable<FileSystemEntity> List(string path, bool recursive = false, bool followLinks = true)
    {
        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        
        foreach (var entry in Directory.EnumerateFileSystemEntries(path, "*", searchOption))
        {
            var type = Directory.Exists(entry) 
                ? FileSystemEntityType.Directory 
                : FileSystemEntityType.File;
            
            // Check for symbolic link
            var info = new FileInfo(entry);
            if (info.LinkTarget != null)
            {
                if (!followLinks)
                {
                    type = FileSystemEntityType.Link;
                }
            }
            
            yield return new FileSystemEntity(entry, type);
        }
    }

    /// <summary>
    /// Lists all entries in a directory asynchronously.
    /// </summary>
    public static async IAsyncEnumerable<FileSystemEntity> ListAsync(string path, bool recursive = false, bool followLinks = true)
    {
        foreach (var entity in List(path, recursive, followLinks))
        {
            yield return entity;
        }
        await Task.CompletedTask;
    }

    /// <summary>
    /// Lists only files in a directory.
    /// </summary>
    public static IEnumerable<string> ListFiles(string path, string pattern = "*", bool recursive = false)
    {
        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        return Directory.EnumerateFiles(path, pattern, searchOption);
    }

    /// <summary>
    /// Lists only directories in a directory.
    /// </summary>
    public static IEnumerable<string> ListDirectories(string path, string pattern = "*", bool recursive = false)
    {
        var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        return Directory.EnumerateDirectories(path, pattern, searchOption);
    }

    #endregion

    #region Directory Operations

    /// <summary>
    /// Renames/moves a directory.
    /// </summary>
    public static void Rename(string source, string destination)
    {
        Directory.Move(source, destination);
    }

    /// <summary>
    /// Renames/moves a directory asynchronously.
    /// </summary>
    public static Task RenameAsync(string source, string destination)
    {
        Rename(source, destination);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates a symbolic link to a directory.
    /// </summary>
    public static void CreateLink(string link, string target)
    {
        Directory.CreateSymbolicLink(link, target);
    }

    /// <summary>
    /// Resolves the target of a symbolic link.
    /// </summary>
    public static string? ResolveLink(string path)
    {
        var info = new DirectoryInfo(path);
        return info.ResolveLinkTarget(true)?.FullName;
    }

    #endregion

    #region Directory Metadata

    /// <summary>
    /// Gets directory statistics.
    /// </summary>
    public static FileStat Stat(string path)
    {
        var info = new DirectoryInfo(path);
        if (!info.Exists)
        {
            return new FileStat
            {
                Type = FileSystemEntityType.NotFound,
                Size = 0,
                Modified = DateTime.MinValue,
                Accessed = DateTime.MinValue,
                Changed = DateTime.MinValue,
                Mode = 0
            };
        }

        return new FileStat
        {
            Type = FileSystemEntityType.Directory,
            Size = 0,
            Modified = info.LastWriteTimeUtc,
            Accessed = info.LastAccessTimeUtc,
            Changed = info.LastWriteTimeUtc,
            Mode = 0x1FF // drwxrwxrwx
        };
    }

    #endregion

    #region Special Directories

    /// <summary>
    /// Gets the current working directory.
    /// </summary>
    public static string GetCurrent() => Directory.GetCurrentDirectory();

    /// <summary>
    /// Sets the current working directory.
    /// </summary>
    public static void SetCurrent(string path) => Directory.SetCurrentDirectory(path);

    /// <summary>
    /// Gets the system temporary directory.
    /// </summary>
    public static string GetSystemTemp() => Path.GetTempPath();

    #endregion
}

/// <summary>
/// Represents a file system entity (file, directory, or link).
/// </summary>
public readonly struct FileSystemEntity
{
    public string Path { get; }
    public FileSystemEntityType Type { get; }

    public FileSystemEntity(string path, FileSystemEntityType type)
    {
        Path = path;
        Type = type;
    }

    public bool IsFile => Type == FileSystemEntityType.File;
    public bool IsDirectory => Type == FileSystemEntityType.Directory;
    public bool IsLink => Type == FileSystemEntityType.Link;

    public string Name => System.IO.Path.GetFileName(Path);
    public string? Parent => System.IO.Path.GetDirectoryName(Path);

    public override string ToString() => $"FileSystemEntity({Path}, {Type})";
}
