using System.Text;

namespace BookWorm.Chat.Infrastructure;

internal sealed class BoundedAgentFileStore : AgentFileStore
{
    private readonly FileSystemAgentFileStore _inner;
    private readonly long _maxFileBytes;
    private readonly int _maxFileCount;
    private readonly int _maxSessionDirectories;
    private readonly long _maxTotalBytes;
    private readonly string _rootFolder;
    private readonly TimeSpan _sessionTtl;
    private readonly TimeProvider _timeProvider;

    public BoundedAgentFileStore(
        string rootFolder,
        long maxTotalBytes,
        long maxFileBytes,
        int maxFileCount,
        int maxSessionDirectories,
        TimeSpan sessionTtl,
        TimeProvider? timeProvider = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootFolder);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxTotalBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxFileBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxFileCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxSessionDirectories);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(sessionTtl, TimeSpan.Zero);

        _rootFolder = Path.GetFullPath(rootFolder);
        _inner = new(_rootFolder);
        _maxTotalBytes = maxTotalBytes;
        _maxFileBytes = maxFileBytes;
        _maxFileCount = maxFileCount;
        _maxSessionDirectories = maxSessionDirectories;
        _sessionTtl = sessionTtl;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public int CleanupExpiredSessions()
    {
        if (!Directory.Exists(_rootFolder))
        {
            return 0;
        }

        var cutoffUtc = _timeProvider.GetUtcNow().UtcDateTime - _sessionTtl;
        var deletedCount = 0;

        List<DirectoryInfo> remaining = [];

        foreach (var dirPath in Directory.EnumerateDirectories(_rootFolder))
        {
            var dirInfo = new DirectoryInfo(dirPath);
            var lastActivityUtc = GetDirectoryLastActivityUtc(dirInfo);

            if (lastActivityUtc < cutoffUtc)
            {
                if (TryDeleteDirectory(dirInfo))
                {
                    deletedCount++;
                }
            }
            else
            {
                remaining.Add(dirInfo);
            }
        }

        if (remaining.Count > _maxSessionDirectories)
        {
            var excess = remaining
                .OrderBy(GetDirectoryLastActivityUtc)
                .Take(remaining.Count - _maxSessionDirectories);

            foreach (var dirInfo in excess)
            {
                if (TryDeleteDirectory(dirInfo))
                {
                    deletedCount++;
                }
            }
        }

        return deletedCount;
    }

    public override async Task WriteAsync(
        string path,
        string content,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(content);

        var contentBytes = Encoding.UTF8.GetByteCount(content);
        if (contentBytes > _maxFileBytes)
        {
            throw new InvalidOperationException(
                $"File '{path}' ({contentBytes} bytes) exceeds the maximum allowed size of {_maxFileBytes} bytes."
            );
        }

        CleanupExpiredSessions();

        var (existingFiles, existingBytes, targetExistingBytes, targetExists) = MeasureDiskUsage(
            path
        );

        var projectedFileCount = targetExists ? existingFiles : existingFiles + 1;
        if (projectedFileCount > _maxFileCount)
        {
            throw new InvalidOperationException(
                $"File memory quota exceeded: maximum file count of {_maxFileCount} reached."
            );
        }

        var projectedBytes = existingBytes - targetExistingBytes + contentBytes;
        if (projectedBytes > _maxTotalBytes)
        {
            throw new InvalidOperationException(
                $"File memory disk quota exceeded: {projectedBytes} bytes exceeds the maximum of {_maxTotalBytes} bytes."
            );
        }

        await _inner.WriteAsync(path, content, cancellationToken).ConfigureAwait(false);
    }

    public override Task<string?> ReadAsync(
        string path,
        CancellationToken cancellationToken = default
    )
    {
        return _inner.ReadAsync(path, cancellationToken);
    }

    public override Task<bool> DeleteAsync(
        string path,
        CancellationToken cancellationToken = default
    )
    {
        return _inner.DeleteAsync(path, cancellationToken);
    }

    public override Task<IReadOnlyList<FileStoreEntry>> ListChildrenAsync(
        string directory,
        CancellationToken cancellationToken = default
    )
    {
        return _inner.ListChildrenAsync(directory, cancellationToken);
    }

    public override Task<bool> FileExistsAsync(
        string path,
        CancellationToken cancellationToken = default
    )
    {
        return _inner.FileExistsAsync(path, cancellationToken);
    }

    public override Task<IReadOnlyList<FileSearchResult>> SearchAsync(
        string directory,
        string pattern,
        string? fileGlob = null,
        bool recursive = false,
        CancellationToken cancellationToken = default
    )
    {
        return _inner.SearchAsync(directory, pattern, fileGlob, recursive, cancellationToken);
    }

    public override Task CreateDirectoryAsync(
        string directory,
        CancellationToken cancellationToken = default
    )
    {
        CleanupExpiredSessions();
        return _inner.CreateDirectoryAsync(directory, cancellationToken);
    }

    private (int FileCount, long TotalBytes, long TargetBytes, bool TargetExists) MeasureDiskUsage(
        string relativeTargetPath
    )
    {
        if (!Directory.Exists(_rootFolder))
        {
            return (0, 0, 0, false);
        }

        var normalizedTarget = Path.GetFullPath(
            Path.Combine(_rootFolder, relativeTargetPath.TrimStart('/', '\\'))
        );

        var fileCount = 0;
        var totalBytes = 0L;
        var targetBytes = 0L;
        var targetExists = false;

        foreach (
            var filePath in Directory.EnumerateFiles(_rootFolder, "*", SearchOption.AllDirectories)
        )
        {
            var info = new FileInfo(filePath);
            if (!info.Exists)
            {
                continue;
            }

            fileCount++;
            totalBytes += info.Length;

            if (string.Equals(info.FullName, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                targetBytes = info.Length;
                targetExists = true;
            }
        }

        return (fileCount, totalBytes, targetBytes, targetExists);
    }

    private static DateTime GetDirectoryLastActivityUtc(DirectoryInfo dirInfo)
    {
        var latest = dirInfo.LastWriteTimeUtc;

        try
        {
            foreach (var file in dirInfo.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                if (file.LastWriteTimeUtc > latest)
                {
                    latest = file.LastWriteTimeUtc;
                }
            }
        }
        catch (IOException)
        {
            // Directory may have been removed concurrently; fall back to directory timestamp.
        }

        return latest;
    }

    private static bool TryDeleteDirectory(DirectoryInfo dirInfo)
    {
        try
        {
            if (dirInfo.Exists)
            {
                dirInfo.Delete(true);
                return true;
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup; ignore transient file locks.
        }
        catch (UnauthorizedAccessException)
        {
            // Best-effort cleanup; ignore transient access errors.
        }

        return false;
    }
}
