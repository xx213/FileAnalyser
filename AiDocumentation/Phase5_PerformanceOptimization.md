# Phase 5: Performance Optimization - Implementation Plan

**Version:** 1.0  
**Status:** In Progress  
**Target:** Improve FileScanner, FilterService, and DuplicateDetectionService performance through multi-threading and caching

---

## 🎯 Performance Goals

| Metric | Current | Target | Improvement |
|--------|---------|--------|------------|
| Scan 100K files | ~8-12s | <4s | 2-3x faster |
| Filter 100K files | ~2-3s | <1s | 2-3x faster |
| Duplicate detection | ~5-8s (20K files) | <2s | 2-4x faster |
| Memory usage | Baseline | -30% | Cache efficiency |
| UI responsiveness | 0.5s lag | <100ms | Perceived speed |

---

## 📊 Performance Analysis

### Current Bottlenecks

**1. FileScanner.ScanDirectoryAsync()**
- **Issue:** Sequential directory traversal and file enumeration
- **Impact:** Single-threaded processing of 100K+ files
- **Solution:** Parallel directory recursion with ConfigureAwait

**Current Code:**
```csharp
// Sequential - processes directories one at a time
foreach (var subDir in directories)
{
    await ScanDirectoryAsync(subDir, results, ...);
}
```

**2. DuplicateDetectionService Hash Calculation**
- **Issue:** Sequential file hashing for each file in duplicate group
- **Impact:** I/O bound - could use Parallel.ForEachAsync
- **Solution:** Parallel file hashing with semaphore throttling

**Current Code:**
```csharp
foreach (var file in sizeGroup)
{
    var hash = await CalculateFileHashAsync(file.FullPath, cancellationToken);
    // ... process hash
}
```

**3. FilterService Pattern Matching**
- **Issue:** Regex compilation happens for each filter operation
- **Impact:** Repeated pattern compilation on same criteria
- **Solution:** Cache compiled regex patterns in FilterCriteria

**Current Code:**
```csharp
private static string WildcardToRegex(string pattern)
{
    var regexPattern = Regex.Escape(pattern)
        .Replace(@"\*", ".*")
        .Replace(@"\?", ".");
    return $"^{regexPattern}$";
}
// Called for every file on every filter operation
```

**4. File Metadata Access**
- **Issue:** Multiple FileInfo object creations and property accesses
- **Impact:** Disk I/O overhead for large file sets
- **Solution:** Batch file metadata caching with smart invalidation

**5. Database Operations**
- **Issue:** Individual entity insertions in loop
- **Impact:** N+1 queries for N files
- **Solution:** Batch insert optimization (already using EF Core, but can tune)

---

## 🔧 Implementation Strategy

### Phase 5A: FileScanner Parallel Optimization (Week 1)

#### Task 5A.1: Implement Parallel Directory Scanning
- Create `ParallelFileScannerOptions` extending `FileScannerOptions`
- Add `MaxDegreeOfParallelism` property (default: Environment.ProcessorCount)
- Implement `ScanDirectoryAsync` with `Parallel.ForEachAsync`
- Add thread-safe result collection with concurrent collections
- Maintain progress reporting across parallel operations

**New Classes:**
- `ParallelFileScannerOptions` - Configuration for parallel scanning
- Extend `FileScanner` with `ScanAsyncParallel()` method

**Test Cases:**
- T01-T05: Parallel scan with various degrees of parallelism
- T06-T10: Progress reporting across parallel operations
- T11-T15: Cancellation in parallel operations
- T16-T20: Memory efficiency with large file sets

#### Task 5A.2: Implement Directory Enumeration Caching
- Cache `Directory.GetDirectories()` and `Directory.GetFiles()` results
- Add cache expiration (30-60 seconds for live FS monitoring)
- Implement cache invalidation on directory changes (FileSystemWatcher integration)
- Add cache statistics for monitoring

**New Classes:**
- `DirectoryEnumerationCache` - In-memory cache for directory listings
- `CacheEntry<T>` - Generic cache entry with TTL

**Test Cases:**
- T21-T25: Cache hit/miss scenarios
- T26-T30: Cache invalidation and refresh

#### Task 5A.3: Optimize FileInfo Access
- Batch file metadata retrieval instead of individual FileInfo creation
- Use `System.IO.EnumerationOptions` for efficient enumeration
- Cache FileInfo results for filtered files
- Reduce repeated `FileInfo` property accesses

**Optimizations:**
```csharp
// Before: Creates FileInfo for each file
var files = Directory.GetFiles(path);
foreach (var f in files)
{
    var info = new FileInfo(f);  // Individual creation
    // ... use info
}

// After: Enumerate with metadata directly
var enumerator = new DirectoryInfo(path).EnumerateFiles();
foreach (var info in enumerator)  // FileInfo directly
{
    // ... use info
}
```

---

### Phase 5B: DuplicateDetectionService Parallel Optimization (Week 2)

#### Task 5B.1: Implement Parallel File Hashing
- Replace sequential foreach with `Parallel.ForEachAsync`
- Add semaphore throttling (default: 4 concurrent hash operations)
- Implement streaming hash calculation for large files
- Add partial hash ("quick hash") option for first 64KB

**New Methods:**
- `CalculateQuickHashAsync()` - Hash first 64KB (already exists, optimize)
- `CalculateStreamingHashAsync()` - Optimized streaming for large files
- `GetMaxDegreeOfParallelism()` - Helper for optimal thread count

**Test Cases:**
- T21-T30: Parallel hashing with throttling
- T31-T40: Quick hash performance vs full hash
- T41-T45: Memory efficiency with parallel hashing

#### Task 5B.2: Implement Hash Result Caching
- Cache file hash results by (FilePath, LastModifiedTime) tuple
- Persist cache to SQLite table `FileHashCache`
- Invalidate cache on file modifications
- Add cache cleanup for deleted files

**New Tables:**
- `FileHashCache(FilePath, LastModified, QuickHash, FullHash, CreatedAt)`

**New Classes:**
- `IFileHashCache` interface
- `FileHashCacheRepository` - Manages cache persistence

**Test Cases:**
- T46-T50: Cache persistence and retrieval
- T51-T55: Cache invalidation on file modification

---

### Phase 5C: FilterService Caching (Week 3)

#### Task 5C.1: Implement Regex Pattern Caching
- Cache compiled regex patterns in `FilterCriteria`
- Create `RegexPatternCache` singleton
- Add cache warming for common patterns
- Implement LRU eviction (max 100 patterns)

**New Classes:**
- `RegexPatternCache` - Singleton cache for compiled patterns
- `CompiledFilterCriteria` - Extends FilterCriteria with compiled patterns

**Optimization:**
```csharp
// Before: Regex compiled every time
private bool MatchesPattern(string name, string pattern)
{
    var regex = new Regex(WildcardToRegex(pattern));
    return regex.IsMatch(name);
}

// After: Pattern cached
private bool MatchesPattern(string name, string pattern)
{
    var regex = _patternCache.GetOrCreate(pattern);
    return regex.IsMatch(name);
}
```

#### Task 5C.2: Implement Filter Results Caching
- Cache filter operation results by (FileSet, Criteria) hash
- Implement incremental filtering (filter on previous results)
- Add cache invalidation on file set changes
- Implement result streaming for large filtered sets

**New Classes:**
- `FilterResultsCache` - Caches filter operation results
- `FilterCacheKey` - Hash-based key for cache lookup

**Test Cases:**
- T56-T60: Pattern caching and hit rate monitoring
- T61-T65: Filter results caching with incremental updates

---

### Phase 5D: ViewModel & UI Performance (Week 4)

#### Task 5D.1: Implement Chunked Result Loading
- Load scan results in chunks (1000 items at a time)
- Use `VirtualizingStackPanel` in WPF for large lists
- Implement lazy-loading for DataGrid
- Add Result virtualization in MainWindowViewModel

**Changes:**
- Update `FileResults` to support virtualization
- Implement `INotifyCollectionChanged` chunking
- Add `LoadMoreResults()` command

#### Task 5D.2: Implement Progress Batching
- Batch progress reports (every 100 files instead of 50)
- Use `Task.Yield()` strategically to prevent UI blocking
- Implement background task priority (normal/low)
- Add UI thread affinity for safe binding updates

**Optimizations:**
```csharp
// Before: Reports every 50 files (UI thread churn)
if (scanProgress.FilesScanned % 50 == 0)
    progress?.Report(scanProgress);

// After: Reports every 500 files, smarter batching
if (scanProgress.FilesScanned % 500 == 0 || 
    DateTime.UtcNow - lastReport > TimeSpan.FromMilliseconds(200))
    progress?.Report(scanProgress);
```

#### Task 5D.3: Implement Statistics Caching
- Cache file statistics calculations
- Reuse statistics from previous scans on same directory
- Implement incremental statistics updates
- Add cache invalidation triggers

---

## 📋 Testing Strategy (3-Tier)

### Tier 1: Unit Performance Tests
- Benchmark individual operations (hashing, pattern matching, filtering)
- Test cache hit rates and memory usage
- Verify correctness of parallel operations
- Mock I/O for isolation

### Tier 2: Integration Performance Tests
- End-to-end scan performance with various file set sizes
- Duplicate detection on 10K, 100K file sets
- Filter performance on large result sets
- Database operation batching verification

### Tier 3: End-to-End Performance Tests
- Real file system scan (1000+ files)
- UI responsiveness under load
- Memory leak detection
- Cancellation behavior under parallel operations

---

## 🎯 Success Criteria

| Criterion | Target | Verification |
|-----------|--------|--------------|
| Scan 100K files | <4 seconds | Benchmark test |
| Filter 100K files | <1 second | Benchmark test |
| Memory usage | <200MB for 100K files | Memory profiler |
| UI responsiveness | <100ms lag | User experience test |
| Test coverage | >85% | Code coverage report |
| All tests pass | 100% | Test run result |
| No breaking changes | Zero | API compatibility check |

---

## 📚 Deliverables

### Code Changes
- [ ] Enhanced FileScanner with parallel scanning option
- [ ] DuplicateDetectionService with parallel hashing
- [ ] FilterService with pattern caching
- [ ] Database caching infrastructure (FileHashCache table)
- [ ] Performance monitoring utilities

### Tests
- [ ] 50+ performance/stress tests across 3 tiers
- [ ] Benchmark utilities for performance measurement
- [ ] Memory profiling helpers

### Documentation
- [ ] Phase5_PerformanceOptimization.md (this file)
- [ ] Performance tuning guide for users
- [ ] Benchmark results and recommendations
- [ ] Testing.md update (new test counts)

### Deliverable Metrics
- **Code:** ~1500-2000 lines (services + tests)
- **Tests:** ~50-60 new tests
- **Documentation:** ~500 lines
- **Expected Total Tests:** 215-225 (after Phase 5)

---

## 🔄 Rollout Plan

### Week 1: FileScanner Optimization
- Task 5A.1-5A.3 implementation and testing
- Benchmark and validate performance improvements
- Integrate parallel scanning option into ViewModel

### Week 2: DuplicateDetectionService Optimization
- Task 5B.1-5B.2 implementation and testing
- Add FileHashCache database table
- Cache warming and invalidation strategies

### Week 3: FilterService & Caching Layer
- Task 5C.1-5C.2 implementation and testing
- Implement global caching infrastructure
- Monitor cache hit rates and efficiency

### Week 4: UI & Final Integration
- Task 5D.1-5D.3 implementation and testing
- Integration testing with all optimization layers
- Performance benchmarking against Phase 4 baseline

### Week 5: Testing & Documentation
- Comprehensive testing suite execution
- Performance profiling and optimization
- Final documentation and commit

---

## 📈 Expected Improvements

### Scan Performance
- **Current:** 8-12s for 100K files
- **Target:** <4s (3x faster)
- **Mechanism:** Parallel directory recursion + enumeration caching

### Duplicate Detection
- **Current:** 5-8s for 20K files
- **Target:** <2s (2-4x faster)
- **Mechanism:** Parallel file hashing + hash caching

### Filter Operations
- **Current:** 2-3s for 100K files
- **Target:** <1s (2-3x faster)
- **Mechanism:** Pattern caching + filter result caching

### UI Responsiveness
- **Current:** 0.5-1s lag on scan operations
- **Target:** <100ms perceived lag
- **Mechanism:** Chunked result loading + progress batching

---

## 🚀 Next Steps

1. Review and approve Phase 5 implementation plan
2. Create performance benchmarking suite
3. Begin Week 1 implementation (FileScanner optimization)
4. Weekly progress reviews and optimization validation
5. Phase 5 completion and Phase 6 planning

---

**Notes:**
- Maintain backward compatibility with existing APIs
- Add optional parallel features (don't break existing async interface)
- Comprehensive benchmarking at each step
- Memory monitoring to prevent leaks
- Cancellation support throughout all parallel operations
