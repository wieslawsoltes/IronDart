// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Text;

namespace IronDart.Runtime.IO;

/// <summary>
/// Native bridges for dart:io file system operations.
/// These replace the Dart VM's native file system calls.
/// </summary>
public static class FileBridge
{
    #region File Existence and Type

    /// <summary>
    /// Checks if a file exists.
    /// </summary>
    public static bool Exists(string path) => File.Exists(path);

    /// <summary>
    /// Checks if a path exists (file or directory).
    /// </summary>
    public static bool PathExists(string path) => Path.Exists(path);

    /// <summary>
    /// Gets the type of a file system entity.
    /// </summary>
    public static FileSystemEntityType GetType(string path, bool followLinks = true)
    {
        if (Directory.Exists(path))
            return FileSystemEntityType.Directory;
        if (File.Exists(path))
            return FileSystemEntityType.File;
        
        // Check for symbolic link
        var info = new FileInfo(path);
        if (info.LinkTarget != null)
            return FileSystemEntityType.Link;
        
        return FileSystemEntityType.NotFound;
    }

    /// <summary>
    /// Checks if a path is a symbolic link.
    /// </summary>
    public static bool IsLink(string path)
    {
        var info = new FileInfo(path);
        return info.LinkTarget != null;
    }

    #endregion

    #region File Reading

    /// <summary>
    /// Reads a file as bytes.
    /// </summary>
    public static byte[] ReadAsBytes(string path) => File.ReadAllBytes(path);

    /// <summary>
    /// Reads a file as bytes asynchronously.
    /// </summary>
    public static Task<byte[]> ReadAsBytesAsync(string path) => File.ReadAllBytesAsync(path);

    /// <summary>
    /// Reads a file as a string.
    /// </summary>
    public static string ReadAsString(string path, Encoding? encoding = null)
    {
        return File.ReadAllText(path, encoding ?? Encoding.UTF8);
    }

    /// <summary>
    /// Reads a file as a string asynchronously.
    /// </summary>
    public static Task<string> ReadAsStringAsync(string path, Encoding? encoding = null)
    {
        return File.ReadAllTextAsync(path, encoding ?? Encoding.UTF8);
    }

    /// <summary>
    /// Reads a file as lines.
    /// </summary>
    public static string[] ReadAsLines(string path, Encoding? encoding = null)
    {
        return File.ReadAllLines(path, encoding ?? Encoding.UTF8);
    }

    /// <summary>
    /// Reads a file as lines asynchronously.
    /// </summary>
    public static Task<string[]> ReadAsLinesAsync(string path, Encoding? encoding = null)
    {
        return File.ReadAllLinesAsync(path, encoding ?? Encoding.UTF8);
    }

    /// <summary>
    /// Opens a file for reading as a stream.
    /// </summary>
    public static Stream OpenRead(string path) => File.OpenRead(path);

    #endregion

    #region File Writing

    /// <summary>
    /// Writes bytes to a file.
    /// </summary>
    public static void WriteAsBytes(string path, byte[] bytes, FileMode mode = FileMode.Create)
    {
        if (mode == FileMode.Append)
        {
            using var stream = new FileStream(path, FileMode.Append, FileAccess.Write);
            stream.Write(bytes);
        }
        else
        {
            File.WriteAllBytes(path, bytes);
        }
    }

    /// <summary>
    /// Writes bytes to a file asynchronously.
    /// </summary>
    public static async Task WriteAsBytesAsync(string path, byte[] bytes, FileMode mode = FileMode.Create)
    {
        if (mode == FileMode.Append)
        {
            await using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.None, 4096, true);
            await stream.WriteAsync(bytes);
        }
        else
        {
            await File.WriteAllBytesAsync(path, bytes);
        }
    }

    /// <summary>
    /// Writes a string to a file.
    /// </summary>
    public static void WriteAsString(string path, string contents, FileMode mode = FileMode.Create, Encoding? encoding = null)
    {
        encoding ??= Encoding.UTF8;
        if (mode == FileMode.Append)
        {
            File.AppendAllText(path, contents, encoding);
        }
        else
        {
            File.WriteAllText(path, contents, encoding);
        }
    }

    /// <summary>
    /// Writes a string to a file asynchronously.
    /// </summary>
    public static async Task WriteAsStringAsync(string path, string contents, FileMode mode = FileMode.Create, Encoding? encoding = null)
    {
        encoding ??= Encoding.UTF8;
        if (mode == FileMode.Append)
        {
            await File.AppendAllTextAsync(path, contents, encoding);
        }
        else
        {
            await File.WriteAllTextAsync(path, contents, encoding);
        }
    }

    /// <summary>
    /// Opens a file for writing as a stream.
    /// </summary>
    public static Stream OpenWrite(string path, FileMode mode = FileMode.Create)
    {
        return new FileStream(path, mode, FileAccess.Write);
    }

    #endregion

    #region File Operations

    /// <summary>
    /// Creates a new file.
    /// </summary>
    public static void Create(string path, bool recursive = false)
    {
        if (recursive)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
        }
        File.Create(path).Dispose();
    }

    /// <summary>
    /// Deletes a file.
    /// </summary>
    public static void Delete(string path) => File.Delete(path);

    /// <summary>
    /// Copies a file.
    /// </summary>
    public static void Copy(string source, string destination, bool overwrite = false)
    {
        File.Copy(source, destination, overwrite);
    }

    /// <summary>
    /// Copies a file asynchronously.
    /// </summary>
    public static async Task CopyAsync(string source, string destination, bool overwrite = false)
    {
        // .NET doesn't have async File.Copy, so we do it manually
        await using var sourceStream = File.OpenRead(source);
        await using var destStream = new FileStream(destination, 
            overwrite ? FileMode.Create : FileMode.CreateNew, 
            FileAccess.Write, FileShare.None, 4096, true);
        await sourceStream.CopyToAsync(destStream);
    }

    /// <summary>
    /// Moves/renames a file.
    /// </summary>
    public static void Move(string source, string destination, bool overwrite = false)
    {
        File.Move(source, destination, overwrite);
    }

    /// <summary>
    /// Renames a file (alias for Move).
    /// </summary>
    public static void Rename(string source, string destination)
    {
        File.Move(source, destination);
    }

    /// <summary>
    /// Renames a file asynchronously.
    /// </summary>
    public static Task RenameAsync(string source, string destination)
    {
        Rename(source, destination);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Creates a symbolic link to a file.
    /// </summary>
    public static void CreateLink(string link, string target)
    {
        File.CreateSymbolicLink(link, target);
    }

    /// <summary>
    /// Resolves the target of a symbolic link.
    /// </summary>
    public static string? ResolveLink(string path)
    {
        var info = new FileInfo(path);
        return info.ResolveLinkTarget(true)?.FullName;
    }

    #endregion

    #region File Metadata

    /// <summary>
    /// Gets file statistics.
    /// </summary>
    public static FileStat Stat(string path)
    {
        var info = new FileInfo(path);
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
            Type = FileSystemEntityType.File,
            Size = info.Length,
            Modified = info.LastWriteTimeUtc,
            Accessed = info.LastAccessTimeUtc,
            Changed = info.LastWriteTimeUtc, // .NET doesn't track change time separately
            Mode = GetFileMode(info)
        };
    }

    /// <summary>
    /// Gets file statistics asynchronously.
    /// </summary>
    public static Task<FileStat> StatAsync(string path) => Task.FromResult(Stat(path));

    /// <summary>
    /// Gets the length of a file in bytes.
    /// </summary>
    public static long Length(string path) => new FileInfo(path).Length;

    /// <summary>
    /// Gets the last modified time of a file.
    /// </summary>
    public static DateTime LastModified(string path) => File.GetLastWriteTimeUtc(path);

    /// <summary>
    /// Sets the last modified time of a file.
    /// </summary>
    public static void SetLastModified(string path, DateTime time)
    {
        File.SetLastWriteTimeUtc(path, time);
    }

    /// <summary>
    /// Gets the last accessed time of a file.
    /// </summary>
    public static DateTime LastAccessed(string path) => File.GetLastAccessTimeUtc(path);

    /// <summary>
    /// Sets the last accessed time of a file.
    /// </summary>
    public static void SetLastAccessed(string path, DateTime time)
    {
        File.SetLastAccessTimeUtc(path, time);
    }

    private static int GetFileMode(FileInfo info)
    {
        // Approximate Unix file mode based on .NET file attributes
        var mode = 0;
        
        if (!info.IsReadOnly)
            mode |= 0x1B6; // rw-rw-rw-
        else
            mode |= 0x124; // r--r--r--
        
        return mode;
    }

    #endregion
}

/// <summary>
/// File system entity type.
/// </summary>
public enum FileSystemEntityType
{
    File,
    Directory,
    Link,
    NotFound
}

/// <summary>
/// File statistics.
/// </summary>
public struct FileStat
{
    public FileSystemEntityType Type { get; set; }
    public long Size { get; set; }
    public DateTime Modified { get; set; }
    public DateTime Accessed { get; set; }
    public DateTime Changed { get; set; }
    public int Mode { get; set; }

    public override string ToString() => 
        $"FileStat(type: {Type}, size: {Size}, modified: {Modified})";
}

/// <summary>
/// Random access file handle.
/// </summary>
public class RandomAccessFile : IDisposable
{
    private readonly FileStream _stream;
    private readonly string _path;
    private bool _disposed;

    public RandomAccessFile(string path, FileMode mode)
    {
        _path = path;
        _stream = new FileStream(path, mode, FileAccess.ReadWrite, FileShare.Read);
    }

    public string Path => _path;
    public long Length => _stream.Length;
    public long Position => _stream.Position;

    public void SetPosition(long position) => _stream.Position = position;
    
    public int ReadByte()
    {
        return _stream.ReadByte();
    }

    public int Read(byte[] buffer, int offset, int count)
    {
        return _stream.Read(buffer, offset, count);
    }

    public Task<int> ReadAsync(byte[] buffer, int offset, int count)
    {
        return _stream.ReadAsync(buffer, offset, count);
    }

    public byte[] ReadSync(int count)
    {
        var buffer = new byte[count];
        var bytesRead = _stream.Read(buffer, 0, count);
        if (bytesRead < count)
            Array.Resize(ref buffer, bytesRead);
        return buffer;
    }

    public void WriteByte(int value)
    {
        _stream.WriteByte((byte)value);
    }

    public void Write(byte[] buffer, int offset, int count)
    {
        _stream.Write(buffer, offset, count);
    }

    public Task WriteAsync(byte[] buffer, int offset, int count)
    {
        return _stream.WriteAsync(buffer, offset, count);
    }

    public void WriteString(string value, Encoding? encoding = null)
    {
        var bytes = (encoding ?? Encoding.UTF8).GetBytes(value);
        _stream.Write(bytes);
    }

    public void Truncate(long length)
    {
        _stream.SetLength(length);
    }

    public void Flush() => _stream.Flush();
    public Task FlushAsync() => _stream.FlushAsync();

    public void Lock(long start, long length)
    {
        if (OperatingSystem.IsWindows())
        {
            _stream.Lock(start, length);
        }
        // File locking not supported on macOS/Linux via FileStream
    }

    public void Unlock(long start, long length)
    {
        if (OperatingSystem.IsWindows())
        {
            _stream.Unlock(start, length);
        }
        // File locking not supported on macOS/Linux via FileStream
    }

    public void Close()
    {
        Dispose();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _stream.Dispose();
            _disposed = true;
        }
    }
}
