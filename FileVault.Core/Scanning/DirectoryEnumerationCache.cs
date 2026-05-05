namespace FileVault.Core.Scanning;

/// <summary>
/// In-memory cache for directory enumeration results.
/// Improves performance by caching Directory.GetDirectories() and Directory.GetFiles() results.
/// </summary>
public class DirectoryEnumerationCache : IDisposable
{
    private class CacheEntry
    {
        public required string[] Values { get; init; }
        public required DateTime CreatedAt { get; init; }
        public required int TTLSeconds { get; init; }

        public bool IsExpired => DateTime.UtcNow - CreatedAt > TimeSpan.FromSeconds(TTLSeconds);
    }

    private readonly Dictionary<string, CacheEntry> _directoryCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, CacheEntry> _fileCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _syncLock = new();
    private volatile bool _disposed = false;
    private int _hitCount = 0;
    private int _missCount = 0;

    /// <summary>
    /// Gets the number of cache hits.
    /// </summary>
    public int HitCount
    {
        get
        {
            lock (_syncLock)
            {
                return _hitCount;
            }
        }
    }

    /// <summary>
    /// Gets the number of cache misses.
    /// </summary>
    public int MissCount
    {
        get
        {
            lock (_syncLock)
            {
                return _missCount;
            }
        }
    }

    /// <summary>
    /// Gets the cache hit rate as a percentage (0-100).
    /// </summary>
    public double HitRate
    {
        get
        {
            lock (_syncLock)
            {
                int total = _hitCount + _missCount;
                return total == 0 ? 0 : _hitCount / (double)total * 100;
            }
        }
    }

    /// <summary>
    /// Gets or caches directory enumeration results.
    /// </summary>
    public string[] GetDirectories(string path, int cacheTTLSeconds)
    {
        ThrowIfDisposed();

        lock (_syncLock)
        {
            // Check cache
            if (_directoryCache.TryGetValue(path, out CacheEntry? entry) && !entry.IsExpired)
            {
                _hitCount++;
                return entry.Values;
            }

            // Cache miss - enumerate and cache
            _missCount++;
        }

        try
        {
            string[] directories = Directory.GetDirectories(path);

            lock (_syncLock)
            {
                _directoryCache[path] = new CacheEntry
                {
                    Values = directories,
                    CreatedAt = DateTime.UtcNow,
                    TTLSeconds = cacheTTLSeconds
                };
            }

            return directories;
        }
        catch (UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// Gets or caches file enumeration results.
    /// </summary>
    public string[] GetFiles(string path, int cacheTTLSeconds)
    {
        ThrowIfDisposed();

        lock (_syncLock)
        {
            // Check cache
            if (_fileCache.TryGetValue(path, out CacheEntry? entry) && !entry.IsExpired)
            {
                _hitCount++;
                return entry.Values;
            }

            // Cache miss - enumerate and cache
            _missCount++;
        }

        try
        {
            string[] files = Directory.GetFiles(path);

            lock (_syncLock)
            {
                _fileCache[path] = new CacheEntry
                {
                    Values = files,
                    CreatedAt = DateTime.UtcNow,
                    TTLSeconds = cacheTTLSeconds
                };
            }

            return files;
        }
        catch (UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// Invalidates a specific cache entry.
    /// </summary>
    public void Invalidate(string path)
    {
        ThrowIfDisposed();

        lock (_syncLock)
        {
            _ = _directoryCache.Remove(path);
            _ = _fileCache.Remove(path);
        }
    }

    /// <summary>
    /// Clears all cached entries.
    /// </summary>
    public void Clear()
    {
        ThrowIfDisposed();

        lock (_syncLock)
        {
            _directoryCache.Clear();
            _fileCache.Clear();
        }
    }

    /// <summary>
    /// Resets cache statistics (hit/miss counts).
    /// </summary>
    public void ResetStatistics()
    {
        lock (_syncLock)
        {
            _hitCount = 0;
            _missCount = 0;
        }
    }

    /// <summary>
    /// Gets cache statistics as a formatted string.
    /// </summary>
    public string GetStatistics()
    {
        lock (_syncLock)
        {
            int total = _hitCount + _missCount;
            double hitRate = total == 0 ? 0 : _hitCount / (double)total * 100;
            return $"Hits: {_hitCount}, Misses: {_missCount}, Total: {total}, Hit Rate: {hitRate:F1}%";
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(DirectoryEnumerationCache));
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_syncLock)
        {
            _directoryCache.Clear();
            _fileCache.Clear();
            _disposed = true;
        }
    }
}
