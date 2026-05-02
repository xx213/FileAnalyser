# Phase 5: Performance Optimization - Quick Start Guide

**Status:** 📋 Planning Complete | 🚀 Ready to Implement  
**Duration:** ~4-5 weeks  
**Target Improvement:** 2-4x faster operations

---

## 🎯 Quick Summary

### The Goal
Transform FileAnalyser from a sequential, single-threaded application into a high-performance parallel processing system capable of:
- **Scanning 100K files in <4 seconds** (currently 8-12s)
- **Filtering results in <1 second** (currently 2-3s)
- **Detecting duplicates in 20K files in <2 seconds** (currently 5-8s)
- **Maintaining <100ms UI lag** (currently 0.5-1s)

### The Strategy
```
Current Architecture          Phase 5 Optimized Architecture
═══════════════════════════════════════════════════════════

Scan:                        Scan:
  Directory 1 ──┐              Directory 1 ──┐
               ├─→ Sequential   Directory 2 ──┼─→ Parallel
  Directory 2 ──┤              Directory 3 ──┤    (4 threads)
               ↓               Directory 4 ──┘
  ~8-12s

Hash (Duplicates):           Hash (Duplicates):
  File 1 ──┐                   File 1 ──┐
           ├─→ Sequential       File 2 ──┼─→ Parallel
  File 2 ──┤                   File 3 ──┼─→ (4 concurrent)
           ↓                    File 4 ──┘
  ~5-8s

Filter:                      Filter:
  Pattern ──┐                 Cached ──┐
            ├─→ Recompiled    Pattern ──┼─→ Reused
  Per File ┤    Each Time              └─→ (Zero recomp)
           ↓
  ~2-3s
```

---

## 📅 Week-by-Week Breakdown

### Week 1: FileScanner Parallel Optimization
**Goal:** Speed up directory scanning 3x

**What We're Doing:**
1. ✅ Replace sequential directory recursion with `Parallel.ForEachAsync`
2. ✅ Cache directory listings (avoid re-enumerating same dirs)
3. ✅ Batch FileInfo access (use direct enumeration)

**Expected Result:**
- 100K file scan: 8-12s → <4s
- 20 new tests (Tier 1/2/3)

**Key Files:**
- `FileVault.Core/Scanning/FileScanner.cs` (add parallel method)
- `FileVault.Tests/Services/FileScanner*.cs` (add perf tests)

---

### Week 2: DuplicateDetectionService Parallel Hashing
**Goal:** Speed up duplicate detection 2-4x

**What We're Doing:**
1. ✅ Parallel file hashing with semaphore throttling (4 concurrent)
2. ✅ Cache hash results in database (FilePath → Hash mapping)
3. ✅ Quick hash optimization (first 64KB for pre-filtering)

**Expected Result:**
- 20K file duplicate scan: 5-8s → <2s
- Hash cache hit: +30% speed improvement on re-scans
- 15 new tests

**Key Files:**
- `FileVault.Core/Services/DuplicateDetectionService.cs`
- `FileVault.Data/Models/FileHashCache.cs` (new entity)
- `FileVault.Data/Repositories/FileHashCacheRepository.cs` (new)

---

### Week 3: FilterService Pattern Caching
**Goal:** Speed up filtering 2-3x

**What We're Doing:**
1. ✅ Cache compiled regex patterns (avoid recompilation)
2. ✅ Cache filter results by criteria hash
3. ✅ Implement incremental filtering (filter on previous results)

**Expected Result:**
- 100K file filter: 2-3s → <1s
- Repeated filters: ~instant (cached)
- 10 new tests

**Key Files:**
- `FileVault.Core/Services/FilterService.cs`
- `FileVault.Core/Caching/RegexPatternCache.cs` (new)
- `FileVault.Core/Caching/FilterResultsCache.cs` (new)

---

### Week 4: ViewModel & UI Performance
**Goal:** Eliminate UI lag during operations

**What We're Doing:**
1. ✅ Chunked result loading (1000 items at a time)
2. ✅ Progress report batching (every 500 files instead of 50)
3. ✅ Virtual list support in WPF DataGrid
4. ✅ Statistics caching

**Expected Result:**
- UI lag: 0.5-1s → <100ms
- Large scans (100K+): Smooth, no freezing
- 10 new tests

**Key Files:**
- `FileVault.Desktop/ViewModels/MainWindowViewModel.cs`
- `FileVault.Desktop/Views/MainWindow.xaml` (update DataGrid binding)

---

## 🎓 Technical Highlights

### Parallel.ForEachAsync Pattern
```csharp
var options = new ParallelOptions 
{ 
    MaxDegreeOfParallelism = Environment.ProcessorCount 
};

await Parallel.ForEachAsync(items, options, async (item, ct) =>
{
    await ProcessAsync(item, ct);
});
```

### Regex Pattern Caching
```csharp
// Cache singleton
private static readonly RegexPatternCache _cache = new();

// Usage
var pattern = _cache.GetOrCompile("*.txt");
bool matches = pattern.IsMatch(fileName);
```

### Semaphore Throttling (prevents resource exhaustion)
```csharp
using var semaphore = new SemaphoreSlim(maxConcurrent: 4);

foreach (var file in files)
{
    await semaphore.WaitAsync();
    _ = HashFileAsync(file).ContinueWith(_ => semaphore.Release());
}
```

### Database Caching
```csharp
// Store hash results
INSERT INTO FileHashCache (FilePath, LastModified, QuickHash, FullHash)
VALUES (@path, @modified, @quick, @full);

// On next scan, check cache first
var cached = db.FileHashCache
    .Where(x => x.FilePath == filePath && x.LastModified == fileTime)
    .Select(x => x.FullHash)
    .FirstOrDefault();
```

---

## 📊 Performance Benchmarks

### Before Phase 5
```
Scan 10K files:     2-3 seconds
Scan 100K files:    8-12 seconds  ← Bottleneck
Detect duplicates:  5-8 seconds (20K files)
Filter results:     2-3 seconds (100K files)
UI lag:             0.5-1 second during operations
```

### After Phase 5 (Target)
```
Scan 10K files:     <1 second (↓66%)
Scan 100K files:    <4 seconds (↓66%)  ← 3x improvement
Detect duplicates:  <2 seconds (↓60%)  ← 2-4x improvement
Filter results:     <1 second (↓66%)   ← 2-3x improvement
UI lag:             <100ms (↓90%)      ← Responsive
```

---

## 🧪 Testing Approach

### Performance Unit Tests (Tier 1)
- Individual operation benchmarking
- Cache hit/miss scenarios
- Memory allocation tracking

### Integration Tests (Tier 2)
- Multi-operation workflows
- Real file I/O with test fixtures
- Database cache verification

### End-to-End Tests (Tier 3)
- Real file system (1000+ files)
- Memory leak detection
- Parallel cancellation behavior

### Benchmark Framework
- `BenchmarkDotNet` style measurements
- Automatic comparison vs baseline
- Regression detection

---

## 🎯 Success Metrics

| Metric | Current | Target | Test |
|--------|---------|--------|------|
| 100K scan time | 8-12s | <4s | `ScanPerformance_100KFiles_CompleteInUnder4Seconds` |
| 100K filter time | 2-3s | <1s | `FilterPerformance_100KFiles_CompleteInUnder1Second` |
| 20K duplicate time | 5-8s | <2s | `DuplicatePerformance_20KFiles_CompleteInUnder2Seconds` |
| Memory (100K files) | ~300MB | <200MB | `MemoryUsage_100KFiles_UnderLimit` |
| UI lag | 0.5-1s | <100ms | `UIResponsiveness_ScanOperation_SubSecondLag` |
| Parallel scan units | 1 | 4 | `ParallelScanning_UsesMultipleThreads` |
| Hash cache hit rate | 0% | >50% | `FileHashCache_Achieves50PercentHitRate` |
| Pattern cache hit rate | 0% | >80% | `RegexPatternCache_Achieves80PercentHitRate` |

---

## 📈 Implementation Checklist

### Week 1: FileScanner
- [ ] Create `ParallelFileScannerOptions` class
- [ ] Implement `ScanAsyncParallel()` method
- [ ] Create `DirectoryEnumerationCache` class
- [ ] Optimize `FileInfo` access patterns
- [ ] Add 20 performance tests
- [ ] Benchmark and validate improvements
- [ ] Update MainWindowViewModel to use parallel scan option

### Week 2: DuplicateDetectionService
- [ ] Implement `Parallel.ForEachAsync` for file hashing
- [ ] Create `FileHashCacheRepository`
- [ ] Add `FileHashCache` database table/entity
- [ ] Implement cache invalidation logic
- [ ] Add 15 performance tests
- [ ] Benchmark hash caching effectiveness

### Week 3: FilterService Caching
- [ ] Create `RegexPatternCache` singleton
- [ ] Create `FilterResultsCache` class
- [ ] Implement cache warming for common patterns
- [ ] Add incremental filtering support
- [ ] Add 10 performance tests
- [ ] Monitor cache hit rates

### Week 4: ViewModel & UI
- [ ] Implement chunked result loading
- [ ] Update `FileResults` for virtualization
- [ ] Batch progress reports
- [ ] Implement `LoadMoreResults()` command
- [ ] Update XAML for virtual scrolling
- [ ] Add 10 UI performance tests

### Week 5: Final Testing
- [ ] Run full test suite (target: 215-225 tests)
- [ ] Performance profiling
- [ ] Memory leak detection
- [ ] Load testing (1M+ files)
- [ ] Documentation updates
- [ ] Create Phase 5 commit

---

## 🚀 Getting Started (Next Steps)

1. **Review this plan** ✅ (you're reading it!)
2. **Create Phase 5 branch** 
   ```bash
   git checkout -b phase/5-performance-optimization
   ```
3. **Start Week 1** 
   - Begin FileScanner parallel implementation
   - Create benchmark utilities
   - Add directory enumeration cache

4. **Weekly reviews**
   - Validate performance improvements
   - Check test coverage
   - Adjust parallelism tuning if needed

---

## 📚 References

- Microsoft Docs: `Parallel.ForEachAsync` - https://docs.microsoft.com/en-us/dotnet/api/system.threading.tasks.parallel.foreachasync
- Regex Caching Best Practices - https://stackoverflow.com/questions/7618102/regex-performance
- Semaphore Throttling Pattern - https://stackoverflow.com/questions/18966915/parallel-foreach-with-throttling
- .NET Performance Tips - https://docs.microsoft.com/en-us/dotnet/fundamentals/code-analysis/performance

---

**Questions?** Refer to `Phase5_PerformanceOptimization.md` for detailed implementation guidance.
