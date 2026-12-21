# FileVault — Test Index

**Version:** 1.3  
**Branch:** develop  
**Last updated:** 2026  
**Total tests:** 693 (all passing)  
**Framework:** xUnit 3 · .NET 10

This document is the single source of truth for all test methods in the `FileVault.Tests` project.
Each entry maps a test method to its test file, layer, and the SPEC.md section it exercises.

> **Rule:** Whenever a test is added, removed, or renamed, this file and `TESTPLAN.md` must be updated
> in the same commit/PR. See `.github/copilot-instructions.md`.

---

## Table of Contents

1. [Integration Tests](#1-integration-tests)
2. [Service Tests](#2-service-tests)
3. [UI / ViewModel Tests](#3-ui--viewmodel-tests)
4. [Unit Tests](#4-unit-tests)
5. [Summary by Spec Section](#5-summary-by-spec-section)

---

## 1. Integration Tests

### 1.1 `DuplicateGroupsDisplayIntegrationTests.cs`
> Layer: Integration · Spec: §8, §5

| Method | Spec ref |
|--------|----------|
| `DuplicateGroupsDisplay_Calculates_TotalWastedSpace` | §8 Statistics |
| `DuplicateGroupsDisplay_CandidateGroups_CanBeDistinguishedFromConfirmedGroups` | §8 Stage 1/2 |
| `DuplicateGroupsDisplay_Clears_When_NewScan` | §6 Scanning |
| `DuplicateGroupsDisplay_E2E_ScanAndDisplay` | §5, §8 |
| `DuplicateGroupsDisplay_Handles_LargeDataSet` | §14 Non-Functional |
| `DuplicateGroupsDisplay_IdentifiesOriginalInEachGroup` | §8 DuplicateGroup |
| `DuplicateGroupsDisplay_Initializes_With_EmptyCollection` | §5 UI Workflow |
| `DuplicateGroupsDisplay_Loads_MultipleGroups` | §8 |
| `DuplicateGroupsDisplay_Loads_SingleGroup` | §8 |
| `DuplicateGroupsDisplay_ShowsFileMetadata` | §3 Data Model |
| `DuplicateGroupsDisplay_SortsByWastedSpaceDescending` | §8 Statistics |
| `DuplicateGroupsDisplay_Statistics_Calculated` | §8 Statistics |
| `DuplicateGroupsDisplay_Updates_When_GroupsAdded` | §8 |

### 1.2 `EndToEndTests.cs`
> Layer: Integration (full pipeline) · Spec: §6, §7, §8, §10

| Method | Spec ref |
|--------|----------|
| `DeleteFile_GroupWithThreeFiles_GroupRemainsWithTwoFiles` | §10 Delete |
| `DeleteFile_RemovesFromFileResults_AndDuplicateGroup` | §10 Delete |
| `DeleteFile_UpdatesTotalDuplicateGroupsAndWastedSpace` | §8 Statistics |
| `Filter_CloudFilesOnly_ReturnsOnlyCloudFiles` | §7 Filtering |
| `Filter_CombinedCriteria_AllApplied` | §7 Filtering |
| `Filter_EmptyCollection_ReturnsEmpty` | §7 Filtering |
| `Filter_FromDate_ExcludesOlderFiles` | §7 Filtering |
| `Filter_LocalFilesOnly_ReturnsOnlyLocalFiles` | §7 Filtering |
| `Filter_MaxSize_ExcludesLargeFiles` | §7 Filtering |
| `Filter_MinSize_ExcludesSmallFiles` | §7 Filtering |
| `Filter_NoActiveFilters_ReturnsAll` | §7 Filtering |
| `Filter_SizeRange_ReturnsOnlyFilesInRange` | §7 Filtering |
| `Filter_ToDate_ExcludesNewerFiles` | §7 Filtering |
| `FullPipeline_ScanThenFilterByExtension_ReturnsOnlyMatchingFiles` | §6, §7 |
| `FullPipeline_ScanThenFilterBySize_ReturnsOnlyLargeFiles` | §6, §7 |
| `KeepFile_LeavesCollectionsUnchanged_SetsStatusMessage` | §10 Keep |
| `ViewModel_ApplyFilters_CloudFilesOnly_UpdatesFilteredResults` | §7 |
| `ViewModel_ApplyFilters_DateRange_UpdatesFilteredResults` | §7 |
| `ViewModel_ApplyFilters_MinSize_UpdatesFilteredResults` | §7 |
| `ViewModel_ClearFilters_ResetsFilteredResultsAndAdvancedFields` | §7 |
| `ViewModel_FilterSummary_UpdatedAfterApply` | §7 |

### 1.3 `MainWindowViewModelIntegrationTests.cs`
> Layer: Integration (smoke) · Spec: §5, §6

| Method | Spec ref |
|--------|----------|
| `MainWindowViewModel_Scan_AddsFilesToCollection` | §6 Scanning |

### 1.4 `MainWindowViewModelPipelineTests.cs`
> Layer: Integration · Spec: §6, §8

| Method | Spec ref |
|--------|----------|
| `FullPipeline_AfterScan_IsScanning_IsFalse` | §6 Scanning |
| `FullPipeline_AfterScan_ScanProgress_Is100` | §6 Scanning |
| `FullPipeline_ScanErrorText_IsEmpty_WhenScanSucceeds` | §6, §12 |
| `FullPipeline_ScanThenDetect_ProducesConsistentTotalCounts` | §6, §8 |
| `FullPipeline_StatusMessage_ContainsFilesFoundAfterScan` | §6 Scanning |

### 1.5 `RealTimeFileScanIntegrationTests.cs`
> Layer: Integration · Spec: §6, §4.1

| Method | Spec ref |
|--------|----------|
| `Database_SavesFiles_CanRetrieveThem` | §3 Data Model |
| `DebugTrace_CompleteFlow_LogsEachStep` | §6 Scanning |
| `EndToEnd_ScanToDatabaseToCollection_FilesAppearInCollection` | §6 Scanning |
| `FileResultsCollection_AddFiles_UpdatesCount` | §6, §14 |
| `FileScanner_FindsFilesInTempFolder_ReturnsNonEmptyList` | §4.1 |
| `ObservableCollection_RaisesChangedNotification_WhenItemsAdded` | §14 Responsiveness |

---

## 2. Service Tests

### 2.1 `DuplicateDetectionServiceTests.cs`
> Layer: Service unit + integration · Spec: §4.2, §8

| Method | Spec ref |
|--------|----------|
| `CalculateFileHashAsync_DifferentFiles_ProduceDifferentHashes` | §4.2 Stage 2 |
| `CalculateFileHashAsync_NonExistentFile_ThrowsFileNotFoundException` | §12 Error Handling |
| `CalculateFileHashAsync_SameFile_ProducesSameHash` | §4.2 Stage 2 |
| `DetectDuplicatesAsync_DifferentSizes_ReturnsEmpty` | §4.2 Stage 1 |
| `DetectDuplicatesAsync_EmptyCollection_ReturnsEmpty` | §4.2 |
| `DetectDuplicatesAsync_FullIdentification_SetsFullyConfirmed` | §4.2 Stage 2 |
| `DetectDuplicatesAsync_InaccessibleFiles_SkipsGracefully` | §12 Error Handling |
| `DetectDuplicatesAsync_MultipleDuplicateGroups_IdentifiesOriginalForEach` | §8 DuplicateGroup |
| `DetectDuplicatesAsync_MultipleDuplicateGroups_ReturnsMultipleGroups` | §8 |
| `DetectDuplicatesAsync_MultipleFilesWithSuffixes_IdentifiesShortestBaseNameAsOriginal` | §8 DuplicateGroup |
| `DetectDuplicatesAsync_QuickPrefilterWithCloudIgnore_ReturnsMetadataCandidatesWithoutFullConfirmation` | §4.2 Options |
| `DetectDuplicatesAsync_SameDateFiles_UsesAlphabeticalOrder` | §8 DuplicateGroup |
| `DetectDuplicatesAsync_SameSizeDifferentContent_ReturnsEmpty` | §4.2 Stage 2 |
| `DetectDuplicatesAsync_SingleFile_ReturnsEmpty` | §4.2 |
| `DetectDuplicatesAsync_ThreeIdenticalFiles_ReturnsSingleGroup` | §8 |
| `DetectDuplicatesAsync_TwoIdenticalFiles_ReturnsDuplicate` | §8 |
| `DetectDuplicatesAsync_WithCancellation_ThrowsOperationCanceledException` | §14 Cancellation |
| `DetectDuplicatesAsync_WithDuplicates_DuplicateFilesExcludesOriginal` | §8 DuplicateGroup |
| `DetectDuplicatesAsync_WithDuplicates_SetsOriginalFileForAllGroups` | §8 DuplicateGroup |
| `DetectDuplicatesAsync_WithProgress_ReportsProgress` | §4.2 Progress |
| `GetDuplicateStatistics_EmptyGroups_ReturnsZeroStatistics` | §8 Statistics |
| `GetDuplicateStatistics_ValidGroups_ReturnsCorrectStatistics` | §8 Statistics |
| *(1 `[InlineData]` theory row)* | §4.2 |

### 2.2 `FileAnalysisServiceTests.cs`
> Layer: Service unit · Spec: §4.5

| Method | Spec ref |
|--------|----------|
| `T01_AnalyzeFilesAsync_EmptyCollection_ReturnsZeroStatistics` | §4.5 |
| `T02_AnalyzeFilesAsync_SingleFile_CalculatesCorrectly` | §4.5 |
| `T03_AnalyzeFilesAsync_MultipleFiles_CalculatesAverageAndMedian` | §4.5 |
| `T04_AnalyzeFilesAsync_CountsUniqueFileTypes` | §4.5 |
| `T05_AnalyzeFilesAsync_TracksMostCommonFileType` | §4.5 |
| `T06_AnalyzeFilesAsync_CountsCloudFiles` | §4.5, §4.6 |
| `T07_AnalyzeFilesAsync_CountsFilesNotOnDisk` | §4.5 |
| `T08_FormatFileSize_BytesToKB_FormatsCorrectly` | §4.5 |
| `T09_FormatFileSize_BytesToMB_FormatsCorrectly` | §4.5 |
| `T10_FormatFileSize_BytesToGB_FormatsCorrectly` | §4.5 |
| `T11_FormatFileSize_BytesRaw_FormatsCorrectly` | §4.5 |
| `T12_GetLargestFiles_ReturnsTopNFiles` | §4.5 |
| `T13_GetLargestFiles_RequestsMoreThanAvailable_ReturnsAllFiles` | §4.5 |
| `T14_GetSizeRanges_CategorizesFilesCorrectly` | §4.5 |
| `T15_AnalyzeFilesAsync_WithProgress_ReportsCalls` | §4.5 |
| `T16_AnalyzeFilesAsync_LargeFilesPercentage_CalculatesCorrectly` | §4.5 |
| `T17_GetStatisticsByTypeAsync_BreaksDownByExtension` | §4.5 |
| `T18_GetStatisticsByTypeAsync_CalculatesPercentages` | §4.5 |
| `T19_AnalyzeFilesAsync_HandlesNoExtensionFiles` | §4.5 |
| `T20_AnalyzeFilesAsync_FormattingConsistency_AllPropertiesFilled` | §4.5 |
| `T21_AnalyzeFilesAsync_WithCancellation_CancelsOperation` | §14 Cancellation |
| `T22_AnalyzeFilesAsync_LargeFileCollection_PerformsReasonably` | §14 Non-Functional |
| `T23_GetSizeRanges_AllRangesPresent_AlwaysIncludesAllKeys` | §4.5 |
| `T24_GetStatisticsByTypeAsync_EmptyCollection_ReturnsEmptyDictionary` | §4.5 |
| `T25_FormatFileSize_TB_FormatsCorrectly` | §4.5 |

### 2.3 `FileScanner_ParallelScanTests.cs`
> Layer: Service unit + integration · Spec: §4.1, §14

| Method | Spec ref |
|--------|----------|
| `T01: DefaultMaxDegreeOfParallelism_EqualsProcessorCount` | §4.1 |
| `T02: ValidateParallel_WithValidOptions_ReturnsTrue` | §4.1 |
| `T03: ValidateParallel_MaxDegreeZero_ReturnsFalse` | §4.1, §12 |
| `T04: ValidateParallel_CacheTTLTooSmall_ReturnsFalse` | §4.1, §12 |
| `T05: DefaultSettings_AreOptimized` | §4.1, §13 |
| `T06: DirectoryEnumerationCache_GetDirectories_WithValidPath_ReturnsDirs` | §4.1 |
| `T07: DirectoryEnumerationCache_GetFiles_WithValidPath_ReturnsFiles` | §4.1 |
| `T08: DirectoryEnumerationCache_CacheHit_OnSecondCall_IncrementsHitCount` | §4.1, §14 |
| `T09: DirectoryEnumerationCache_CacheMiss_OnNewPath_IncrementsMissCount` | §4.1 |
| `T10: DirectoryEnumerationCache_Clear_RemovesAllEntries` | §4.1 |
| `T11: ScanAsyncParallel_WithValidDirectory_ReturnsFiles` | §4.1 |
| `T12: ScanAsyncParallel_WithSubdirectories_FindsAllFiles` | §4.1 |
| `T13: ScanAsyncParallel_WithParallelismLevel4_CompletesSuccessfully` | §4.1, §14 |
| `T14: ScanAsyncParallel_WithCachingEnabled_ImprovesPerformance` | §14 |
| `T15: ScanAsyncParallel_WithProgress_ReportsProgress` | §4.1 Progress |
| `T16: ScanAsyncParallel_WithPreCancelledToken_ThrowsOperationCanceledException` | §14 Cancellation |
| `T17: ScanAsyncParallel_InvalidDirectory_ThrowsDirectoryNotFoundException` | §12 |
| `T18: ScanAsyncParallel_NullPath_ThrowsArgumentNullException` | §12 |
| `T19: ScanAsyncParallel_FilterOptions_AppliesFiltersCorrectly` | §4.1 Options |
| `T20: ScanAsyncParallel_MaxDegreeOfParallelism8_CompletesSuccessfully` | §4.1, §14 |
| `T21: ScanAsyncParallel_EmptyDirectory_ReturnsEmptyList` | §4.1 |
| `T22: ScanAsyncParallel_DeepDirectoryStructure_FindsAllFiles` | §4.1 |
| `T23: ScanAsyncParallel_ConcurrentCollections_ThreadSafe` | §14 Thread safety |
| `T24: ScanAsyncParallel_LargeFileSet_CompletesInReasonableTime` | §14 Non-Functional |
| `T25: ScanAsyncParallel_ParallelVsSequential_ParallelIsFasterOrEqual` | §14 Non-Functional |

### 2.4 `FilterServiceTests.cs`
> Layer: Service unit · Spec: §4.3, §7

| Method | Spec ref |
|--------|----------|
| `T01_ApplyFiltersAsync_NoFilters_ReturnsAllFiles` | §4.3 |
| `T02_ApplyFiltersAsync_EmptyCollection_ReturnsEmpty` | §4.3 |
| `T03_SearchByName_WildcardPattern_FindsMatches` | §7 Name filter |
| `T04_SearchByName_SingleCharacterWildcard_FindsMatches` | §7 Name filter |
| `T05_SearchByName_CaseInsensitive_FindsMatches` | §7 Name filter |
| `T06_FilterBySize_MinimumSize_FiltersCorrectly` | §7 Size filter |
| `T07_FilterBySize_MaximumSize_FiltersCorrectly` | §7 Size filter |
| `T08_FilterBySize_Range_FiltersCorrectly` | §7 Size filter |
| `T09_FilterByExtension_IncludeMode_FiltersCorrectly` | §7 Extension |
| `T10_FilterByExtension_ExcludeMode_FiltersCorrectly` | §7 Extension |
| `T11_FilterByCloudStatus_CloudOnly_FiltersCorrectly` | §7 Cloud filter |
| `T12_FilterByCloudStatus_LocalOnly_FiltersCorrectly` | §7 Cloud filter |
| `T13_FilterByDiskStatus_OnDiskOnly_FiltersCorrectly` | §7 |
| `T14_FilterByDate_DateRange_FiltersCorrectly` | §7 Date filter |
| `T15_ApplyFiltersAsync_MultipleFilters_AllMustMatch` | §7 |
| `T16_ApplyFiltersAsync_WithProgress_ReportsCalls` | §4.3 |
| `T17_ApplyFiltersAsync_ComplexCriteria_AppliesAll` | §7 |
| `T18_FilterCriteria_Validate_DetectsInvalidSizeRange` | §12 Error Handling |
| `T19_FilterCriteria_Validate_DetectsConflictingCloudStatus` | §12 Error Handling |
| `T20_FilterCriteria_HasActiveFilters_DetectsActiveFilters` | §4.3 |
| `T21_ApplyFiltersAsync_WithCancellation_CancelsOperation` | §14 Cancellation |
| `T22_SearchByName_NoMatches_ReturnsEmpty` | §7 |
| `T23_FilterByExtension_CaseInsensitive_HandlesVariations` | §7 Extension |
| `T24_FilterByExtension_WithAndWithoutDot_HandlesBoth` | §7 Extension |
| `T25_FilterBySize_BoundaryValues_IncludesExactMatches` | §7 Size filter |

---

## 3. UI / ViewModel Tests

### 3.1 `MainWindowViewModelDuplicateTests.cs`
> Layer: UI / ViewModel · Spec: §8, §5 Step 4

| Method | Spec ref |
|--------|----------|
| `ConfirmDuplicatesAsync_ShowsStep2StatusMessage` | §8 Stage 2 |
| `ConfirmDuplicatesCommand_WithFiles_IsEnabled` | §8 |
| `ConfirmDuplicatesCommand_WithOnlyUniqueSizes_IsEnabled` | §8 Stage 2 |
| `DetectDuplicatesAsync_ShowsStatusMessage` | §8 Auto detect |
| `DetectDuplicatesAsync_UpdatesFileRowStatuses_ForOriginalAndDuplicateFiles` | §8, §6 DataGrid |
| `DetectDuplicatesCommand_NoFiles_IsDisabled` | §8 |
| `DetectDuplicatesCommand_WhileScanning_IsDisabled` | §8 |
| `DetectDuplicatesCommand_WithFiles_IsEnabled` | §8 |
| `DuplicateDetectionStageSummary_ReflectsCandidateAndConfirmedCounts` | §8 Statistics |
| `DuplicateGroups_Collection_CanBePopulated` | §8 |
| `DuplicateStatistics_CalculationAndDisplay_IsAccurate` | §8 Statistics |
| `KeepAllOriginals_MarksAllSuggestedOriginals_ToKeep` | §10 Keep |
| `KeepAllOriginalsCommand_CanExecute_WhenOriginalFilesExist` | §10 Keep |
| `OriginalFiles_AfterDetectDuplicates_IsPopulated` | §8 DuplicateGroup |
| `OriginalFiles_OnMultipleDetections_IsClearedAndRepopulated` | §8 |
| `OriginalFiles_WithDuplicateOriginals_NoDuplicateEntries` | §8 |
| `QuickIdentifyDuplicatesAsync_InitializesOperationProgressState` | §8 Stage 1, §11 |
| `QuickIdentifyDuplicatesAsync_MapsCandidateDuplicates_ToCandidateVisualState` | §8, §5 |
| `QuickIdentifyDuplicatesAsync_ShowsStep1StatusMessage` | §8 Stage 1 |
| `QuickIdentifyDuplicatesCommand_WithFiles_IsEnabled` | §8 |
| `QuickIdentifyDuplicatesCommand_WithOnlyUniqueSizes_IsEnabled` | §8 Stage 1 |
| `StepCommands_BecomeEnabled_WhenScanningEnds_AndFilesExist` | §5, §8 |
| `TotalDuplicateGroups_PropertyNotification_WorksCorrectly` | §8 Statistics |
| *(1 `[InlineData]` theory row)* | §8 |

### 3.2 `MainWindowViewModelFilterTests.cs`
> Layer: UI / ViewModel · Spec: §7, §5 Step 3

| Method | Spec ref |
|--------|----------|
| `ClearFilters_ResetsAllAdvancedFilterProperties` | §7 |
| `CloudFilesOnly_Default_IsFalse` | §7 |
| `CloudFilesOnly_SetTrue_RaisesPropertyChanged` | §7 |
| `FilterCriteria_WithCloudFilesOnly_HasActiveFilters` | §7 |
| `FilterCriteria_WithDateRange_HasActiveFilters` | §7 |
| `FilterCriteria_WithMinSize_HasActiveFilters` | §7 |
| `FromDate_SetValue_RaisesPropertyChanged` | §7 |
| `LocalFilesOnly_Default_IsFalse` | §7 |
| `LocalFilesOnly_SetTrue_RaisesPropertyChanged` | §7 |
| `MaxSizeFilter_Default_IsZero` | §7, §13 |
| `MaxSizeFilter_SetValue_RaisesPropertyChanged` | §7 |
| `MinSizeFilter_Default_IsZero` | §7, §13 |
| `MinSizeFilter_SetValue_RaisesPropertyChanged` | §7 |
| `T26_FilterCriteria_InitialState_IsEmpty` | §7 |
| `T27_FilteredResults_InitialState_IsEmpty` | §7 |
| `T28_FilterSummary_InitialState_ShowsNoFilter` | §7 |
| `T29_NameFilter_Property_Works` | §7 |
| `T30_ExtensionFilter_Property_Works` | §7 |
| `T31_MinSizeFilter_Property_Works` | §7 |
| `T32_MaxSizeFilter_Property_Works` | §7 |
| `T33_CloudOnlyFilter_Toggle_Works` | §7 |
| `T34_PropertyChanged_OnFilterUpdate_RaisesEvent` | §7 |
| `T35_ApplyFiltersAsync_WithNamePattern_FiltersResults` | §7 |
| `T36_ApplyFiltersAsync_WithSizeRange_FiltersResults` | §7 |
| `T37_ApplyFiltersAsync_MultipleCriteria_AppliesAll` | §7 |
| `T38_ClearFilters_ResetsAllFilters` | §7 |
| `T39_ApplyFiltersAsync_UpdatesFilterSummary` | §7 |
| `T40_ApplyFiltersAsync_WithCancellation_Completes` | §14 Cancellation |
| `T41_ApplyFiltersAsync_NoFileResults_ShowsEmptyFiltered` | §7 |
| `T42_FilterCriteria_Construction_PopulatesFromProperties` | §7 |
| `T43_ApplyFiltersAsync_MultipleApplications_ReplacesPreviousResults` | §7 |
| `T44_ExtensionFilter_ParsesCommaSeparatedList` | §7 Extension |
| `T45_DateRangeFilter_HandlesNullDates` | §7 Date filter |
| `ToDate_SetValue_RaisesPropertyChanged` | §7 |

### 3.3 `MainWindowViewModelP1Tests.cs`
> Layer: UI / ViewModel · Spec: §10 File Actions, §6 Scanning

| Method | Spec ref |
|--------|----------|
| `OpenFileCommand_Execute_CallsOpenFileWithCorrectPath` | §10 Open File |
| `OpenFileCommand_IsNotNull` | §10 |
| `OpenFolderCommand_Execute_CallsOpenContainingFolderWithCorrectPath` | §10 Open Folder |
| `OpenFolderCommand_IsNotNull` | §10 |
| `StartScanCommand_CanExecute_ReturnsFalse_WhenFolderDoesNotExist` | §6 |
| `StartScanCommand_CanExecute_ReturnsFalse_WhenFolderPathIsEmpty` | §6 |
| `StartScanCommand_CanExecute_ReturnsFalse_WhenIsScanning` | §6 |
| `StartScanCommand_CanExecute_ReturnsTrue_WhenFolderExistsAndNotScanning` | §6 |

### 3.4 `MainWindowViewModelP2Tests.cs`
> Layer: UI / ViewModel · Spec: §5 UI Workflow, §3 Data Model

| Method | Spec ref |
|--------|----------|
| `CanRedo_InitialState_IsFalse` | §10 Undo/Redo |
| `CanUndo_InitialState_IsFalse` | §10 Undo/Redo |
| `DatabaseInfo_AfterConstruction_ContainsSQLite` | §5 Header |
| `DatabaseInfo_AfterConstruction_IsNonEmpty` | §5 Header |
| `DuplicateGroups_InitialState_IsEmpty` | §8 |
| `FileResults_InitialState_IsEmpty` | §6 |
| `HasScanError_BeforeAnyScan_IsFalse` | §6, §12 |
| `ScanErrorText_BeforeAnyScan_IsEmptyString` | §6, §12 |
| `TotalBytesScanned_InitialState_IsZero` | §6 |
| `TotalDuplicateGroups_InitialState_IsZero` | §8 |
| `TotalFilesFound_InitialState_IsZero` | §6 |
| `TotalWastedSpaceBytes_InitialState_IsZero` | §8 Statistics |

### 3.5 `MainWindowViewModelStatisticsTests.cs`
> Layer: UI / ViewModel · Spec: §8 Statistics, §5 Step 3

| Method | Spec ref |
|--------|----------|
| `T26_FileStatistics_InitialValues_AreDefault` | §8 |
| `T27_FileTypeStatistics_InitialState_IsEmpty` | §4.5 |
| `T28_SizeRangeStatistics_InitialState_IsEmpty` | §4.5 |
| `T29_LargestFiles_InitialState_IsEmpty` | §4.5 |
| `T30_ShowAdvancedStatistics_ToggleProperty_Works` | §5 Step 3 |
| `T31_PropertyChanged_OnStatisticsUpdate_RaisesEvent` | §14 |
| `T32_AnalyzeStatisticsAsync_UpdatesFileStatistics` | §4.5 |
| `T33_AnalyzeStatisticsAsync_UpdatesFileTypeStatistics` | §4.5 |
| `T34_AnalyzeStatisticsAsync_PopulatesLargestFiles` | §4.5 |
| `T35_AnalyzeStatisticsAsync_WithCancellation_Completes` | §14 |
| `T36_AnalyzeStatisticsAsync_HandlesEmptyFiles` | §4.5 |
| `T37_AnalyzeStatisticsAsync_MultipleCalls_ReplacesPreviousResults` | §4.5 |
| `T38_AnalyzeStatisticsAsync_SizeRangeStats_ArePopulated` | §4.5 |
| `T39_ToggleAdvancedStatistics_TogglesProperty` | §5 |
| `T40_AnalyzeStatisticsAsync_PreservesUserPreferences` | §5 |

### 3.6 `MainWindowViewModelTests.cs`
> Layer: UI / ViewModel · Spec: §5–§10

| Method | Spec ref |
|--------|----------|
| `AfterCancelScan_ClearResults_RemovesPartialResults` | §6 Cancel ⚠️ *failing* |
| `CancelScanCommand_CanExecuteChanged_FiredWhenIsScanningChanges` | §6 |
| `CancelScanCommand_Execute_WhenNotScanning_DoesNotThrow` | §6 |
| `CancelScanCommand_WhenNotScanning_CannotExecute` | §6 |
| `CancelScanCommand_WhenScanning_CanExecute` | §6 |
| `CancelScanCommand_WhileScanning_CanExecute` | §6 |
| `CanRedo_InitiallyFalse` | §10 |
| `CanUndo_InitiallyFalse` | §10 |
| `ClearResultsCommand_CanExecuteChanged_FiredWhenIsScanningChanges` | §6 |
| `ClearResultsCommand_Execute_ClearsDuplicateGroupsAndStats` | §8 |
| `ClearResultsCommand_Execute_ClearsFileResults` | §6 |
| `ClearResultsCommand_Execute_DisablesItselfAfterClear` | §5 |
| `ClearResultsCommand_Execute_ResetsStatistics` | §8 |
| `ClearResultsCommand_WhenNoResults_CannotExecute` | §5 |
| `ClearResultsCommand_WhenResultsExistAndNotScanning_CanExecute` | §5 |
| `ClearResultsCommand_WhenScanning_CannotExecute` | §5 |
| `Constructor_WithNullFileEntryRepository_ThrowsArgumentNullException` | §2 |
| `Constructor_WithNullFileScanner_ThrowsArgumentNullException` | §2 |
| `Constructor_WithNullScanJobRepository_ThrowsArgumentNullException` | §2 |
| `Constructor_WithValidDependencies_Initializes` | §2 |
| `DeleteDuplicatesAsync_ServiceThrows_SetsErrorStatusMessage` | §12 |
| `DeleteDuplicatesAsync_WhenConfirmationDeclined_DoesNotCallService` | §10 |
| `DeleteDuplicatesAsync_WhenConfirmed_CallsExportServiceDeleteDuplicates` | §10 |
| `DeleteDuplicatesAsync_WithNoActionableGroups_SetsStatusMessage` | §10 |
| `DeleteDuplicatesCommand_CanExecute_FalseWhenNoDuplicateGroups` | §10 |
| `DeleteDuplicatesCommand_CanExecute_TrueWhenActionableGroupExists` | §10 |
| `DeleteFile_EmptyPath_DoesNothing` | §10 |
| `DeleteFileCommand_Execute_RemovesEntryFromFileResults` | §10 |
| `DeleteFileCommand_Execute_RemovesGroupWhenOnlyOneDuplicateRemains` | §10 |
| `DeleteFileCommand_Execute_WithNonExistentFile_SetsDeletedStatus` | §10, §12 |
| `DeleteFileCommand_Execute_WithNullParam_DoesNotThrow` | §12 |
| `DeleteFileCommand_IsAlwaysExecutable` | §10 |
| `DeleteFileCommand_IsNotNull` | §10 |
| `DetectDuplicatesCommand_AfterAllFilesRemoved_BecomesDisabled` | §8 |
| `DetectDuplicatesCommand_AfterClearResults_IsDisabled` | §8 |
| `DetectDuplicatesCommand_AfterFileAdded_BecomesEnabled` | §8 |
| `DetectDuplicatesCommand_CanExecute_WhenFilesExistAndNotScanning` | §8 |
| `DetectDuplicatesCommand_CanExecuteChangedFired_WhenFileAdded` | §8 |
| `DetectDuplicatesCommand_CanExecuteChangedFired_WhenFileRemoved` | §8 |
| `DetectDuplicatesCommand_CanExecuteChangedFired_WhenIsScanningChanges` | §8 |
| `DetectDuplicatesCommand_CannotExecute_WhenNoFiles` | §8 |
| `DetectDuplicatesCommand_CannotExecute_WhenScanning` | §8 |
| `DetectDuplicatesCommand_ClearResultsAfter_ResetsDuplicateState` | §8 |
| `DetectDuplicatesCommand_DuplicateFilesExcludesOriginal` | §8 |
| `DetectDuplicatesCommand_InitialState_IsDisabled` | §8 |
| `DetectDuplicatesCommand_MultipleFiles_NotScanning_IsEnabled` | §8 |
| `DetectDuplicatesCommand_MultipleGroups_AllPopulated` | §8 |
| `DetectDuplicatesCommand_NoDuplicatesFound_EmptyGroupsAndZeroCounts` | §8 |
| `DetectDuplicatesCommand_NoFiles_AndScanning_IsDisabled` | §8 |
| `DetectDuplicatesCommand_PopulatesDuplicateGroups` | §8 |
| `DetectDuplicatesCommand_SetsOriginalFileOnGroup` | §8 |
| `DetectDuplicatesCommand_SetsWastedSpaceBytes` | §8 |
| `DetectDuplicatesCommand_WhenScanningEnds_BecomesEnabledAgain` | §8 |
| `DetectDuplicatesCommand_WhenScanningStarts_BecomesDisabled` | §8 |
| `DuplicateGroup_DuplicateFiles_ExcludesOriginal` | §8 |
| `DuplicateGroup_DuplicateFiles_ReturnsAllWhenNoOriginalIdentified` | §8 |
| `DuplicateGroup_HasIdentifiedOriginal_FalseWhenOriginalFileNull` | §8 |
| `DuplicateGroup_HasIdentifiedOriginal_TrueWhenOriginalFileSet` | §8 |
| `DuplicateGroup_WastedSpaceBytes_CalculatedCorrectly` | §8 |
| `DuplicateGroup_WastedSpaceBytes_ZeroForSingleFilePair` | §8 |
| `DuplicateGroups_InitiallyEmpty` | §8 |
| `EndToEnd_MultipleScanSessions_MaintainSeparateRecords` | §6, §3 |
| `EndToEnd_ProgressReporting_UpdatesInRealTime` | §6, §14 |
| `EndToEnd_ScanDirectory_FindsAllFiles` | §6 ⚠️ *failing* |
| `EndToEnd_ScanDirectory_PersistsToDatabase` | §6, §3 |
| `ExportDeduplicatedLibraryAsync_WhenFolderBrowserCancelled_SetsInvalidMessage` | §9 |
| `ExportDeduplicatedLibraryAsync_WithNoFiles_SetsStatusMessage` | §9 |
| `ExportDeduplicatedLibraryAsync_WithValidFolder_CallsExportService` | §9 |
| `ExportDuplicatesJsonAsync_WithNoDuplicateGroups_ReturnsEarly` | §9 |
| `ExportOriginalsAsync_WhenFolderBrowserCancelled_SetsInvalidMessage` | §9 |
| `ExportOriginalsAsync_WithNoDuplicateGroups_SetsStatusMessage` | §9 |
| `ExportOriginalsAsync_WithValidFolder_CallsExportService` | §9 |
| `ExportUniqueFilesAsync_WhenFolderBrowserCancelled_SetsInvalidMessage` | §9 |
| `ExportUniqueFilesAsync_WithNoFiles_SetsStatusMessage` | §9 |
| `ExportUniqueFilesAsync_WithValidFolder_CallsExportService` | §9 |
| `FileResults_ReturnsSameInstance` | §6 |
| `FolderPath_PropertyChanged_RaisesNotification` | §6 |
| `IsScanning_PropertyChanged_RaisesNotification` | §6 |
| `KeepAllOriginals_CalledTwice_SecondCallMarksZeroNewFiles` | §10 |
| `KeepAllOriginals_WithNoOriginals_SetsStatusMessage` | §10 |
| `KeepAllOriginals_WithOriginals_SetsStatusMessageWithCount` | §10 |
| `KeepAllOriginalsCommand_CanExecute_FalseWhenNoOriginals` | §10 |
| `KeepAllOriginalsCommand_CanExecute_TrueWhenOriginalsPresent` | §10 |
| `KeepFileCommand_Execute_SetsStatusMessage` | §10 |
| `KeepFileCommand_Execute_WithNullParam_DoesNotThrow` | §10, §12 |
| `KeepFileCommand_IsAlwaysExecutable` | §10 |
| `KeepFileCommand_IsNotNull` | §10 |
| `OnScanProgress_BatchesVisibleFileCount_Every25Files` | §6 ⚠️ *failing* |
| `OnScanProgress_UpdatesViewModelProperties` | §6 ⚠️ *failing* |
| `OpenFileCommand_Execute_CallsOpenFile_WithCorrectPath` | §10 |
| `OpenFileCommand_Execute_WhenServiceThrows_SetsStatusMessage` | §10, §12 |
| `OpenFileCommand_Execute_WithNullParam_DoesNotCallService` | §10 |
| `OpenFileCommand_IsAlwaysExecutable` | §10 |
| `OpenFileCommand_IsNotNull` | §10 |
| `OpenFolderCommand_Execute_CallsOpenContainingFolder_WithCorrectPath` | §10 |
| `OpenFolderCommand_Execute_WhenServiceThrows_SetsStatusMessage` | §10, §12 |
| `OpenFolderCommand_Execute_WithNullParam_DoesNotCallService` | §10 |
| `OpenFolderCommand_IsAlwaysExecutable` | §10 |
| `OpenFolderCommand_IsNotNull` | §10 |
| `OperationProgressText_InitializesWithIdleDefaults` | §11 Operation Monitor |
| `RangeObservableCollection_AddRange_FiresSingleResetNotification` | §14 Batching |
| `RangeObservableCollection_SingleAdd_FiresAddNotification` | §14 |
| `RedoDelete_WithEmptyStack_DoesNothing` | §10 Undo/Redo |
| `RelayCommand_DefaultCanExecute_ReturnsTrue` | §2 |
| `RelayCommand_RaiseCanExecuteChanged_NotifiesCanExecuteChanged` | §2 |
| `RelayCommand_WithAction_ExecutesAction` | §2 |
| `RelayCommand_WithParameterizedAction_ExecutesWithParameter` | §2 |
| `ScanAsync_LargeResultSet_AllFilesAppearInFileResults` | §6 ⚠️ *failing* |
| `ScanAsync_LargeResultSet_ProgressStreamedFiles_AllAppearInFileResults` | §6 |
| `ScanAsync_NoDuplicatesInFileResults_WhenFilesReportedBothViaProgressAndReturn` | §6 |
| `ScanProgress_PropertyChanged_RaisesNotification` | §6 |
| `SelectFolderCommand_ExecutesWithoutException` | §6 |
| `StartScanAsync_CreatesScanJobRecord` | §6, §3 |
| `StartScanAsync_WithInvalidPath_DoesNotStartScan` | §6, §12 |
| `StartScanAsync_WithValidFiles_SavesFilesToDatabase` | §6, §3 |
| `StartScanCommand_WhileScanning_CannotExecute` | §6 |
| `StartScanCommand_WithEmptyPath_CannotExecute` | §6 |
| `StartScanCommand_WithNonexistentPath_CannotExecute` | §6 |
| `StartScanCommand_WithValidPath_CanExecute` | §6 |
| `StatusMessage_PropertyChanged_RaisesNotification` | §6 |
| `TotalDuplicateGroups_InitiallyZero` | §8 |
| `TotalFilesFound_IsReadOnly` | §6 |
| `UndoDelete_WithEmptyStack_DoesNothing` | §10 |
| *(2 `[InlineData]` theory rows)* | §6, §8 |

---

## 4. Unit Tests

### 4.1 `ConverterTests.cs`
> Layer: UI unit · Spec: §5 UI Workflow

| Method | Spec ref |
|--------|----------|
| `Convert_False_ReturnsCollapsed` | §5 |
| `Convert_False_ReturnsVisible` | §5 |
| `Convert_NonBool_ReturnsCollapsed` | §5 |
| `Convert_NonBool_ReturnsVisible` | §5 |
| `Convert_Null_ReturnsCollapsed` | §5 |
| `Convert_Null_ReturnsVisible` | §5 |
| `Convert_True_ReturnsCollapsed` | §5 |
| `Convert_True_ReturnsVisible` | §5 |
| `ConvertBack_Collapsed_ReturnsFalse` | §5 |
| `ConvertBack_Collapsed_ReturnsTrue` | §5 |
| `ConvertBack_Hidden_ReturnsFalse` | §5 |
| `ConvertBack_Visible_ReturnsFalse` | §5 |
| `ConvertBack_Visible_ReturnsTrue` | §5 |

### 4.2 `DuplicateDetectionLargeScaleTests.cs`
> Layer: Unit (in-memory, no I/O) · Spec: §4.2, §8, §14

| Method | Spec ref |
|--------|----------|
| `DetectDuplicates_100kFiles_DuplicateFilesCountIsFilesPerGroupMinusOne` | §8 |
| `DetectDuplicates_100kFiles_EachGroupHasCorrectFileCount` | §8 |
| `DetectDuplicates_100kFiles_EveryGroupHasIdentifiedOriginal` | §8 DuplicateGroup |
| `DetectDuplicates_100kFiles_OriginalIsShortestNameInGroup` | §8 DuplicateGroup |
| `DetectDuplicates_100kFiles_ProgressCallbackIsFired` | §4.2 Progress |
| `DetectDuplicates_100kFiles_QuickPrefilterPath_CompletesEvenWithCancelledToken` | §14 |
| `DetectDuplicates_100kFiles_ReturnsCorrectGroupCount` | §8 |
| `DetectDuplicates_100kFiles_TotalWastedSpaceMatchesSum` | §8 Statistics |
| `DetectDuplicates_100kFiles_WastedSpaceBytesIsCorrectPerGroup` | §8 |
| `DetectDuplicates_AllUniqueFileSizes_ReturnsNoGroups` | §4.2 Stage 1 |
| `DetectDuplicates_EmptyInput_ReturnsNoGroups` | §4.2 |
| `DetectDuplicates_SingleLargeGroup_100kFilesAllSameSize_ReturnsOneGroup` | §14 |
| `GetDuplicateStatistics_100kFiles_DuplicatePercentageIsNonZero` | §8 Statistics |
| `GetDuplicateStatistics_100kFiles_LargestGroupSizeIsFilesPerGroup` | §8 Statistics |
| `GetDuplicateStatistics_100kFiles_TotalDuplicateFilesIsCorrect` | §8 Statistics |
| `GetDuplicateStatistics_100kFiles_TotalGroupsMatchesDetection` | §8 Statistics |

### 4.3 `DuplicateDetectionOptionsTests.cs`
> Layer: Unit · Spec: §4.2 Options, §13 Defaults, §12

| Method | Spec ref |
|--------|----------|
| `DetectDuplicates_MaxFileSizeToHash_SkipsOversizedFiles` | §4.2 Options |
| `DetectDuplicates_MaxFileSizeToHashZero_NoLimitApplied` | §4.2, §13 |
| `DetectDuplicates_OriginalFile_EarliestLastModifiedWinsOnBaseNameTie` | §8 DuplicateGroup |
| `DetectDuplicates_OriginalFile_ShortestBaseNameWins` | §8 DuplicateGroup |
| `Validate_DefaultOptions_ReturnsTrue` | §13 |
| `Validate_LargeDuplicateGroupThresholdOf1_ReturnsFalse` | §4.2, §12 |
| `Validate_LargeDuplicateGroupThresholdOf2_ReturnsTrue` | §4.2 |
| `Validate_MaxFileSizeEqualToMin_ReturnsTrue` | §4.2 |
| `Validate_MaxFileSizeLessThanMin_ReturnsFalse` | §4.2, §12 |
| `Validate_NegativeMaxFileSizeToHash_ReturnsFalse` | §4.2, §12 |
| `Validate_NegativeMinFileSizeBytes_ReturnsFalse` | §4.2, §12 |
| `Validate_SimilarityThresholdAbove100_ReturnsFalse` | §4.2, §12 |
| `Validate_SimilarityThresholdBelow0_ReturnsFalse` | §4.2, §12 |
| `Validate_ZeroMaxFileSizeToHash_MeansNoLimit_ReturnsTrue` | §4.2, §13 |
| `Validate_ZeroMinFileSizeBytes_ReturnsTrue` | §4.2, §13 |
| *(1 `[InlineData]` theory row)* | §4.2 |

### 4.4 `ExportAndFilterP2Tests.cs`
> Layer: Unit · Spec: §7, §9

| Method | Spec ref |
|--------|----------|
| `ApplyFilters_CloudFilesOnly_ExcludesLocalFiles` | §7 |
| `ApplyFilters_CloudOnlyAndLocalOnlyBothTrue_ThrowsArgumentException` | §7, §12 |
| `ApplyFilters_LocalFilesOnly_ExcludesCloudFiles` | §7 |
| `ExportDeduplicatedLibrary_NoDuplicates_CopiesAllFiles` | §9 |
| `ExportDeduplicatedLibrary_ProducesOriginalsAndUniqueFiles` | §9 |
| `ExportToCsv_PathContainsComma_FieldIsQuoted` | §9 |
| `ExportToCsv_PathContainsDoubleQuote_FieldIsEscapedAndQuoted` | §9 |
| `ExportToCsv_PlainPath_FieldIsNotQuoted` | §9 |

### 4.5 `ExportServiceCloudTests.cs`
> Layer: Unit · Spec: §4.4, §4.6

| Method | Spec ref |
|--------|----------|
| `ExportUniqueFilesToFolderAsync_DownloadsCloudFile_WhenCloudServiceProvided` | §4.4, §4.6 |
| `ExportUniqueFilesToFolderAsync_SkipsCopy_WhenDestinationMatches` | §4.4 |

### 4.6 `ExportServiceRetryTests.cs`
> Layer: Unit · Spec: §4.4, §12, §13

| Method | Spec ref |
|--------|----------|
| `CloudDownload_AlwaysFails_SkipsFileAfterMaxRetries` | §4.4 Retry, §12, §13 |
| `CloudDownload_FailsThenSucceeds_RetriesAndEventuallyReturnsResult` | §4.4 Retry, §13 |
| `CloudDownload_LargeFile_DownloadIsAttempted` | §4.4 Timeout |

### 4.7 `ExportServiceTests.cs`
> Layer: Unit · Spec: §4.4, §9

| Method | Spec ref |
|--------|----------|
| `DeleteDuplicatesAsync_DeletesDuplicates_KeepsOriginal` | §10, §4.4 |
| `DeleteDuplicatesAsync_ReportsProgress` | §4.4 |
| `DeleteDuplicatesAsync_SkipsGroup_WhenNoIdentifiedOriginal` | §10 |
| `ExportDeduplicatedLibraryAsync_ExportsCloudFiles_AsCopiedFiles` | §9 |
| `ExportDeduplicatedLibraryAsync_ExportsOnlyUniqueFilesAndOriginals` | §9 |
| `ExportDeduplicatedLibraryAsync_PreservesRelativeFolderStructure` | §9 |
| `ExportDeduplicatedLibraryAsync_RecreatesEmptyFolders` | §9 |
| `ExportDeduplicatedLibraryAsync_RenamesCollidingDestinationFiles_WithTimestampSuffix` | §9 |
| `ExportDuplicatesToJsonAsync_EmptyCollection_WritesEmptyArray` | §9 |
| `ExportDuplicatesToJsonAsync_NullOrEmptyPath_Throws` | §9, §12 |
| `ExportDuplicatesToJsonAsync_SingleGroup_CorrectProperties` | §9 |
| `ExportDuplicatesToJsonAsync_WastedSpace_IsCorrect` | §9, §8 |
| `ExportToCsvAsync_CancellationRequested_Throws` | §14 |
| `ExportToCsvAsync_EmptyCollection_OnlyHeader` | §9 |
| `ExportToCsvAsync_FileNameWithComma_IsQuoted` | §9 |
| `ExportToCsvAsync_FileNameWithQuote_IsEscaped` | §9 |
| `ExportToCsvAsync_MultipleFiles_CorrectRowCount` | §9 |
| `ExportToCsvAsync_NullOrEmptyPath_Throws` | §9, §12 |
| `ExportToCsvAsync_SingleFile_WritesDataRow` | §9 |
| `ExportToCsvAsync_WritesHeaderRow` | §9 |
| `ExportToJsonAsync_EmptyCollection_WritesEmptyArray` | §9 |
| `ExportToJsonAsync_MultipleFiles_CorrectCount` | §9 |
| `ExportToJsonAsync_NullOrEmptyPath_Throws` | §9, §12 |
| `ExportToJsonAsync_SingleFile_CorrectProperties` | §9 |
| `ExportUniqueFilesToFolderAsync_ExportsOnlyUniqueFiles` | §9 |
| `CopyAllFilesToFolderAsync_CopiesFileToDestination` | §9 |
| `CopyAllFilesToFolderAsync_EmptyList_CompletesWithoutError` | §9 |
| `CopyAllFilesToFolderAsync_PreservesRelativeFolderStructure` | §9 |
| `CopyAllFilesToFolderAsync_ReportsProgress` | §9 |
| `CopyAllFilesToFolderAsync_SkipsCloudOnlyFiles` | §9 |

### 4.8 `FileEntryRepositoryTests.cs`
> Layer: Data unit · Spec: §3 Data Model

| Method | Spec ref |
|--------|----------|
| `T01_AddAsync_WithValidEntry_SavesSuccessfully` | §3 FileEntry |
| `T02_GetByIdAsync_WithValidId_ReturnsEntry` | §3 |
| `T03_GetAllAsync_WithMultipleEntries_ReturnsAll` | §3 |
| `T04_GetByScanJobAsync_WithValidScanJobId_ReturnsEntriesForJob` | §3 |
| `T05_ExistsAsync_WithExistingPath_ReturnsTrue` | §3 |
| `T06_ExistsAsync_WithNonExistentPath_ReturnsFalse` | §3 |
| `T07_UpdateAsync_WithValidEntry_UpdatesSuccessfully` | §3 |
| `T08_DeleteAsync_WithValidId_RemovesEntry` | §3 |
| `T09_GetCountByScanJobAsync_WithValidScanJobId_ReturnsCorrectCount` | §3 |
| `T10_GetByFullPathAsync_WithValidPath_ReturnsEntry` | §3 |

### 4.9 `FileEntryViewModelTests.cs`
> Layer: UI unit · Spec: §6 DataGrid, §5

| Method | Spec ref |
|--------|----------|
| `LocationIcon_IsCloud_ForCloudFiles` | §6 DataGrid |
| `LocationIcon_IsComputer_ForLocalFiles` | §6 DataGrid |
| `StatusColor_IsDarkBlue_WhenOriginalIdentifiedInDuplicateGroup` | §6 DataGrid |
| `StatusColor_IsGoldenrod_WhenCandidateDuplicate` | §6 DataGrid |
| `StatusColor_IsGreen_WhenOriginalAndNoDuplicates` | §6 DataGrid |
| `StatusColor_IsLightBlue_WhenMarkedDuplicate` | §6 DataGrid |
| `StatusColor_IsRed_WhenDuplicate` | §6 DataGrid |

### 4.10 `USBViewerViewModelTests.cs` (new)
> Layer: UI unit · Spec: §14

| Method | Spec ref |
|--------|----------|
| `Initialize_Loads_AllDrives_And_StartsMonitoring` | §14 Initialization |
| `RefreshDrives_Updates_ObservableCollection` | §14 Real-Time Updates |
| `DriveDetected_Event_Adds_ToCollection` | §14 Real-Time Updates |
| `DriveRemoved_Event_Removes_FromCollection` | §14 Real-Time Updates |
| `OpenFolder_Command_CallsFileService` | §14 UI: USBDriveCard |
| `ScanDrive_Command_Invokes_Callback` | §14 UI: USBDriveCard |
| `ShowNoDrivesMessage_Visible_WhenEmpty` | §14 UI: USBViewerPage |
| `Dispose_Stops_Monitoring` | §14 Integration |

### 4.11 `FileScannerCloudDetectionTests.cs`
> Layer: Unit · Spec: §4.6, §3 FileEntry

| Method | Spec ref |
|--------|----------|
| `Scan_DetectCloudFilesFalse_FileUnderOneDrive_NotMarkedCloud` | §4.6 |
| `Scan_FileUnderDropboxFolder_IsMarkedIsCloudFile` | §4.6 |
| `Scan_FileUnderNonCloudFolder_IsNotMarkedIsCloudFile` | §4.6 |
| `Scan_FileUnderOneDriveFolder_IsMarkedIsCloudFile` | §4.6 |

### 4.11 `FileScannerOptionsTests.cs`
> Layer: Unit · Spec: §4.1 Options, §13 Defaults

| Method | Spec ref |
|--------|----------|
| `ExcludeFolders_Default_ContainsBin` | §13 |
| `ExcludeFolders_Default_ContainsGit` | §13 |
| `ExcludeFolders_Default_ContainsNodeModules` | §13 |
| `ExcludeFolders_Default_ContainsObj` | §13 |
| `ExcludeFolders_Default_ContainsPycache` | §13 |
| `ExcludeFolders_Default_ContainsRecycleBin` | §13 |
| `ExcludeFolders_Default_ContainsSystemVolumeInformation` | §13 |
| `ExcludeFolders_Default_ContainsVs` | §13 |
| `IsRecursive_Default_IsTrue` | §13 |
| `MaxDepth_Default_IsZero` | §13 |
| `Scan_DefaultOptions_ExcludesFolderNamed_bin` | §4.1, §13 |
| `Scan_DefaultOptions_ExcludesFolderNamed_git` | §4.1, §13 |
| `Scan_DefaultOptions_ExcludesFolderNamed_obj` | §4.1, §13 |
| `Scan_InaccessibleDirectory_AddsToErrorsAndContinues` | §12 |
| `Scan_IsComplete_FiredExactlyOnce` | §4.1 |
| `Scan_MaxDepth1_OnlyReturnsRootLevelFiles` | §4.1 |

### 4.12 `LocalCloudFileServiceTests.cs`
> Layer: Unit · Spec: §4.6

| Method | Spec ref |
|--------|----------|
| `DownloadToTempAsync_CreatesTempFile_WhenNotOnDisk` | §4.6 |
| `DownloadToTempAsync_ReturnsLocalPath_WhenFileExistsLocally` | §4.6 |

### 4.13 `MainWindowViewModelExportCommandTests.cs`
> Layer: UI / ViewModel · Spec: §9, §10

| Method | Spec ref |
|--------|----------|
| `DeleteDuplicatesAsync_CallsExportService_WhenConfirmed` | §10 |
| `DeleteDuplicatesAsync_DoesNotCallService_WhenCancelled` | §10 |
| `DeleteDuplicatesAsync_SetsStatusMessage_WhenNoDeletableGroups` | §10 |
| `DeleteDuplicatesCommand_IsDisabled_WhenNoDuplicateGroupsWithOriginal` | §10 |
| `DeleteDuplicatesCommand_IsEnabled_WhenGroupHasIdentifiedOriginalAndDuplicates` | §10 |
| `DeleteDuplicatesCommand_IsNotNull` | §10 |
| `ExportCsvAsync_SetsStatusMessage_OnServiceException` | §9, §12 |
| `ExportCsvAsync_SetsStatusMessage_OnSuccess` | §9 |
| `ExportCsvAsync_WhenDialogCancelled_DoesNotCallService` | §9 |
| `ExportCsvCommand_CallsExportService_WhenFilesExistAndPathSelected` | §9 |
| `ExportCsvCommand_CanExecute_WhenFilesExist` | §9 |
| `ExportCsvCommand_CannotExecute_WhenNoFiles` | §9 |
| `ExportCsvCommand_IsNotNull` | §9 |
| `ExportDeduplicatedLibraryAsync_CallsExportService` | §9 |
| `ExportDeduplicatedLibraryCommand_CanExecute_WhenUniqueOrOriginalFilesExist` | §9 |
| `ExportDeduplicatedLibraryCommand_IsNotNull` | §9 |
| `ExportDuplicatesJsonAsync_CallsExportService` | §9 |
| `ExportDuplicatesJsonAsync_SetsStatusMessage_OnSuccess` | §9 |
| `ExportDuplicatesJsonAsync_WhenDialogCancelled_DoesNotCallService` | §9 |
| `ExportDuplicatesJsonCommand_CanExecute_WhenDuplicatesExist` | §9 |
| `ExportDuplicatesJsonCommand_CannotExecute_WhenNoDuplicates` | §9 |
| `ExportDuplicatesJsonCommand_IsNotNull` | §9 |
| `ExportJsonAsync_CallsExportService_WhenFilesExistAndPathSelected` | §9 |
| `ExportJsonAsync_WhenDialogCancelled_DoesNotCallService` | §9 |
| `ExportJsonCommand_CannotExecute_WhenNoFiles` | §9 |
| `ExportJsonCommand_IsNotNull` | §9 |
| `ExportOriginalsAsync_CallsExportService` | §9 |
| `ExportOriginalsAsync_WhenDialogCancelled_DoesNotCallService` | §9 |
| `ExportOriginalsCommand_CanExecute_WhenDuplicatesExist` | §9 |
| `ExportOriginalsCommand_CannotExecute_WhenNoDuplicates` | §9 |
| `ExportOriginalsCommand_IsNotNull` | §9 |
| `ExportUniqueFilesAsync_CallsExportService` | §9 |
| `ExportUniqueFilesCommand_IsDisabled_BeforeDuplicateAnalysisRuns` | §9 |
| `ExportUniqueFilesCommand_IsNotNull` | §9 |
| `CopyAllFilesToFolderAsync_CallsService_WithCorrectSourceRoot` | §9 |
| `CopyAllFilesToFolderAsync_SetsStatusMessage_OnSuccess` | §9 |
| `CopyAllFilesToFolderAsync_SetsStatusMessage_WhenNoFiles` | §9 |
| `CopyAllFilesToFolderAsync_WhenFolderPickerCancelled_DoesNotCallService` | §9 |
| `CopyAllFilesToFolderAsync_WhenServiceThrows_SetsErrorStatusMessage` | §9 |
| `CopyAllFilesToFolderCommand_IsDisabled_WhenNoFiles` | §9 |
| `CopyAllFilesToFolderCommand_IsDisabled_WhileScanning` | §9 |
| `CopyAllFilesToFolderCommand_BecomesEnabled_WhenScanFinishes` | §9 |
| `CopyAllFilesToFolderCommand_IsEnabled_AfterFilesAdded` | §9 |
| `CopyAllFilesToFolderCommand_IsNotNull` | §9 |
| `ExportButtons_AreDisabled_ByDefault_BeforeAnyScan(csv)` | §9 |
| `ExportButtons_AreDisabled_ByDefault_BeforeAnyScan(json)` | §9 |
| `ExportButtons_AreDisabled_ByDefault_BeforeAnyScan(copy)` | §9 |
| `ExportButtons_AreDisabled_WhileScanIsRunning(csv)` | §9 |
| `ExportButtons_AreDisabled_WhileScanIsRunning(json)` | §9 |
| `ExportButtons_AreDisabled_WhileScanIsRunning(copy)` | §9 |
| `ExportButtons_BecomeEnabled_WhenScanCompletes(csv)` | §9 |
| `ExportButtons_BecomeEnabled_WhenScanCompletes(json)` | §9 |
| `ExportButtons_BecomeEnabled_WhenScanCompletes(copy)` | §9 |
| `ExportButtons_BecomeDisabled_AfterClearResults(csv)` | §9 |
| `ExportButtons_BecomeDisabled_AfterClearResults(json)` | §9 |
| `ExportButtons_BecomeDisabled_AfterClearResults(copy)` | §9 |
| `ExportCsv_DefaultFileName_IsSlugOfFolderPath(C:\folder1\sub, .csv, c-folder1-sub.csv)` | §9 |
| `ExportCsv_DefaultFileName_IsSlugOfFolderPath(C:\folder1\sub, .json, c-folder1-sub.json)` | §9 |
| `ExportCsv_DefaultFileName_IsSlugOfFolderPath(D:\My Docs\Reports, .csv, d-my_docs-reports.csv)` | §9 |
| `ExportCsv_DefaultFileName_IsSlugOfFolderPath(G:\a\b\c, .json, g-a-b-c.json)` | §9 |
| `ExportCsv_OpensFile_AfterSuccessfulSave` | §9 |
| `ExportCsv_DoesNotOpenFile_WhenDialogCancelled` | §9 |
| `ExportJson_OpensFile_AfterSuccessfulSave` | §9 |
| `ExportJson_DoesNotOpenFile_WhenDialogCancelled` | §9 |
| `CopyAllFilesToFolder_OpensFolder_AfterSuccessfulCopy` | §9 |
| `CopyAllFilesToFolder_DoesNotOpenFolder_WhenNoFiles` | §9 |
| `BuildExportFileName_ReturnsDefault_WhenFolderPathEmpty` | §9 |

### 4.14 `MainWindowViewModelUndoRedoTests.cs`
> Layer: UI / ViewModel · Spec: §10 Undo/Redo

| Method | Spec ref |
|--------|----------|
| `CanRedo_IsFalse_OnStartup` | §10 |
| `CanUndo_IsFalse_OnStartup` | §10 |
| `DeleteFile_GroupDropsBelowTwo_RemovesGroup` | §10 |
| `DeleteFile_NonExistent_RemovesEntryFromFileResults` | §10, §12 |
| `DeleteFile_SetsCanRedo_False` | §10 |
| `DeleteFile_SetsCanUndo_True` | §10 |
| `DeleteFile_StatusMessage_ContainsUndo` | §10 |
| `MultipleDeletes_CanUndoAll` | §10 |
| `NewDelete_ClearsRedoStack` | §10 |
| `RedoDelete_RemovesEntryAgain` | §10 |
| `RedoDelete_SetsCanRedo_FalseWhenStackEmpty` | §10 |
| `RedoDelete_SetsCanUndo_True` | §10 |
| `RedoDelete_StatusMessage_ContainsFilename` | §10 |
| `RedoDelete_WhenStackEmpty_DoesNothing` | §10 |
| `RedoDeleteCommand_CannotExecute_OnStartup` | §10 |
| `RedoDeleteCommand_IsNotNull` | §10 |
| `UndoDelete_RestoresEntryAtOriginalIndex` | §10 |
| `UndoDelete_RestoresEntryToFileResults` | §10 |
| `UndoDelete_RestoresRemovedDuplicateGroup` | §10 |
| `UndoDelete_SetsCanRedo_True` | §10 |
| `UndoDelete_SetsCanUndo_FalseWhenStackEmpty` | §10 |
| `UndoDelete_StatusMessage_ContainsRestoredFilename` | §10 |
| `UndoDelete_UpdatesTotals` | §10, §8 |
| `UndoDelete_WhenStackEmpty_DoesNothing` | §10 |
| `UndoDeleteCommand_CannotExecute_OnStartup` | §10 |
| `UndoDeleteCommand_IsNotNull` | §10 |

### 4.15 `P3MiscTests.cs`
> Layer: Unit · Spec: §4.1, §3

| Method | Spec ref |
|--------|----------|
| `GetAllAsync_ReturnsEntriesWithMixedCaseFileType` | §3 FileEntry |
| `GetByScanJobAsync_ReturnsOnlyEntriesForThatJob` | §3 |
| `GetCompletedAsync_DoesNotReturnFailedJobs` | §3 ScanJob |
| `GetCompletedAsync_EmptyDatabase_ReturnsEmptyList` | §3 ScanJob |
| `GetRunningAsync_DoesNotReturnCompletedOrFailedJobs` | §3 ScanJob |
| `Scan_FollowSymbolicLinksFalse_DefaultValue_IsCorrect` | §4.2 Options, §13 |
| `Scan_RealDirectory_NoSymlinks_ReturnsNormalFiles` | §4.1 |
| *(1 `[SupportedOSPlatform]` decorated method)* | §14 Platform |

### 4.16 `ScanJobRepositoryTests.cs`
> Layer: Data unit · Spec: §3 Data Model

| Method | Spec ref |
|--------|----------|
| `T01_AddAsync_WithValidScanJob_SavesSuccessfully` | §3 ScanJob |
| `T02_GetByIdAsync_WithValidId_ReturnsScanJob` | §3 |
| `T03_GetAllAsync_WithMultipleScanJobs_ReturnsAll` | §3 |
| `T04_GetLatestAsync_WithMultipleScanJobs_ReturnsNewest` | §3 |
| `T05_GetByStartPathAsync_WithValidPath_ReturnsScanJobs` | §3 |
| `T06_GetCompletedAsync_WithMixedStatus_ReturnsOnlyCompleted` | §3 |
| `T07_GetRunningAsync_WithMixedStatus_ReturnsOnlyRunning` | §3 |
| `T08_UpdateAsync_WithValidScanJob_UpdatesSuccessfully` | §3 |
| `T09_DeleteAsync_WithValidId_RemovesScanJob` | §3 |
| `T10_GetCountAsync_WithMultipleScanJobs_ReturnsCorrectCount` | §3 |
| `T11_GetTotalFilesScannedAsync_WithMultipleScanJobs_ReturnsTotalSum` | §3 |
| `T12_DeleteAsync_WithCascade_RemovesFileEntries` | §3 |

### 4.17 `ScanProgressTests.cs`
> Layer: Unit · Spec: §4.1 ScanProgress, §14 Thread Safety

| Method | Spec ref |
|--------|----------|
| `Clone_AfterMutation_Errors_CloneUnaffected` | §4.1, §14 |
| `Clone_AfterMutation_Errors_OriginalUnaffected` | §4.1, §14 |
| `Clone_AfterMutation_NewFiles_CloneUnaffected` | §4.1, §14 |
| `Clone_AfterMutation_NewFiles_OriginalUnaffected` | §4.1, §14 |
| `Clone_CopiesAllScalarProperties` | §4.1 |
| `Clone_MutatingScalar_DoesNotAffectSnapshot` | §4.1, §14 |

---

## 6. UI Navigation & Resources (NEW)

### 6.1 `UI/Navigation/AppViewModelNavigationTests.cs`
> Layer: UI / ViewModel · Spec: §2, §5

| Method | Spec ref |
|--------|----------|
| `constructor_initializes_navigation_commands` | §5 UI Workflow |
| `constructor_starts_on_home_page` | §5 UI Workflow |
| `navigate_to_home_command_sets_home_page` | §5 UI Workflow |
| `navigate_to_scanner_command_sets_scanner_page` | §5 UI Workflow |
| `navigate_to_storage_command_sets_storage_page` | §5 UI Workflow |
| `navigating_pages_raises_property_changed` | §5 UI Workflow |
| `current_page_title_matches_page_type` | §5 UI Workflow |
| `repeated_navigation_to_same_page_works` | §5 UI Workflow |
| `commands_can_execute` | §5 UI Workflow |

### 6.2 `UI/Navigation/PageDataContextTests.cs`
> Layer: UI / DataContext · Spec: §5

| Method | Spec ref |
|--------|----------|
| `scanner_page_can_accept_main_window_view_model_datacontext` | §5 UI Workflow |
| `storage_page_can_accept_usb_viewer_view_model_datacontext` | §5 UI Workflow |
| `home_page_datacontext_can_be_set` | §5 UI Workflow |
| `scanner_page_initializes_with_no_datacontext` | §5 UI Workflow |

### 6.3 `UI/Pages/PageConstructionTests.cs`
> Layer: UI / XAML · Spec: §5

| Method | Spec ref |
|--------|----------|
| `home_page_constructs_without_error` | §5 UI Workflow |
| `scanner_page_constructs_without_xaml_error` | §5 UI Workflow |
| `storage_page_constructs_without_error` | §5 UI Workflow |
| `home_page_has_name` | §5 UI Workflow |
| `scanner_page_has_name` | §5 UI Workflow |
| `storage_page_has_name` | §5 UI Workflow |
| `all_pages_are_user_controls` (theory) | §5 UI Workflow |

### 6.4 `UI/Resources/ResourceLoadingTests.cs`
> Layer: UI / Resources · Spec: §5, §13

| Method | Spec ref |
|--------|----------|
| `shared_styles_are_available_in_app_resources` | §5 UI Workflow, §13 Configuration |
| `converters_are_available_in_app_resources` | §5 UI Workflow, §13 Configuration |
| `modern_button_style_has_expected_properties` | §5 UI Workflow |
| `card_style_targets_border` | §5 UI Workflow |
| `modern_textbox_style_targets_textbox` | §5 UI Workflow |
| `button_styles_inherit_from_modern_button_style` | §5 UI Workflow |

### 6.5 `UI/Application/ApplicationStartupTests.cs`
> Layer: UI / Application · Spec: §2, §5

| Method | Spec ref |
|--------|----------|
| `application_creates_service_provider` | §2 Solution Structure |
| `main_window_constructs_successfully` | §5 UI Workflow |
| `main_window_has_navbar_grid` | §5 UI Workflow |
| `main_window_resources_include_nav_button_style` | §5 UI Workflow |
| `application_resources_globally_available` | §5 UI Workflow, §13 Configuration |

### 6.6 `UI/Converters/ConverterTests.cs`
> Layer: UI / Converters · Spec: §5

| Method | Spec ref |
|--------|----------|
| `bool_to_visibility_converter_implements_ivalue_converter` | §5 UI Workflow |
| `inverse_bool_to_visibility_converter_implements_ivalue_converter` | §5 UI Workflow |
| `bool_to_visibility_converter_has_convert_method` | §5 UI Workflow |
| `bool_to_visibility_converter_has_convert_back_method` | §5 UI Workflow |
| `inverse_converter_has_convert_method` | §5 UI Workflow |
| `inverse_converter_has_convert_back_method` | §5 UI Workflow |
| `converters_exist_in_correct_namespace` | §5 UI Workflow |
| `converters_are_public` | §5 UI Workflow |

### 6.7 `UI/Binding/USBDriveCardBindingTests.cs`
> Layer: UI / XAML Binding · Spec: §5, §14

| Method | Spec ref |
|--------|----------|
| `percentage_used_is_read_only_computed_property` | §5 UI Workflow, §14 Storage Drive |
| `percentage_used_handles_zero_total_bytes` | §5 UI Workflow |
| `percentage_used_calculation_is_correct` (theory) | §14 Storage Drive |
| `drive_info_PercentageUsed_property_exists_and_is_readable` | §5 UI Workflow |
| `progress_bar_binding_should_use_one_way_mode` | §5 UI Workflow, §14 Storage Drive |
| `show_file_counts_is_computed_property` | §5 UI Workflow |
| `show_file_counts_true_when_folder_count_present` | §5 UI Workflow |

---

## 5. Summary by Spec Section

**Updated to include NEW UI Navigation & Resources tests.**

| SPEC.md Section | Test files that cover it |
|-----------------|--------------------------|
| §2 Solution Structure | `MainWindowViewModelTests` (constructor / RelayCommand) · **NEW** `AppViewModelNavigationTests` (navbar commands) |
| §3 Data Model | `FileEntryRepositoryTests`, `ScanJobRepositoryTests`, `P3MiscTests`, `RealTimeFileScanIntegrationTests`, `EndToEndTests` |
| §4.1 FileScanner | `FileScannerOptionsTests`, `ScanProgressTests`, `FileScanner_ParallelScanTests`, `P3MiscTests`, `RealTimeFileScanIntegrationTests` |
| §4.2 DuplicateDetectionService | `DuplicateDetectionServiceTests`, `DuplicateDetectionOptionsTests`, `DuplicateDetectionLargeScaleTests` |
| §4.3 FilterService | `FilterServiceTests`, `ExportAndFilterP2Tests` |
| §4.4 ExportService | `ExportServiceTests`, `ExportServiceCloudTests`, `ExportServiceRetryTests`, `ExportAndFilterP2Tests` |
| §4.5 FileAnalysisService | `FileAnalysisServiceTests`, `MainWindowViewModelStatisticsTests` |
| §4.6 LocalCloudFileService | `LocalCloudFileServiceTests`, `FileScannerCloudDetectionTests`, `ExportServiceCloudTests` |
| §5 UI Workflow | `MainWindowViewModelTests`, `MainWindowViewModelP2Tests`, `ConverterTests`, `USBViewerViewModelTests` · **NEW** `AppViewModelNavigationTests`, `PageConstructionTests`, `ResourceLoadingTests`, `ApplicationStartupTests`, `USBDriveCardBindingTests` |
| §6 Scanning | `MainWindowViewModelTests`, `MainWindowViewModelP1Tests`, `MainWindowViewModelPipelineTests`, `RealTimeFileScanIntegrationTests`, `EndToEndTests`, `MainWindowViewModelIntegrationTests`, `USBViewerViewModelTests` |
| §7 Filtering | `FilterServiceTests`, `MainWindowViewModelFilterTests`, `ExportAndFilterP2Tests`, `EndToEndTests` |
| §8 Duplicate Detection | `MainWindowViewModelDuplicateTests`, `DuplicateDetectionServiceTests`, `DuplicateGroupsDisplayIntegrationTests`, `EndToEndTests`, `MainWindowViewModelTests` |
| §9 Export | `ExportServiceTests`, `MainWindowViewModelExportCommandTests`, `ExportAndFilterP2Tests` (incl. `CopyAllFilesToFolder` — §9) |
| §10 File Actions | `MainWindowViewModelUndoRedoTests`, `MainWindowViewModelTests`, `MainWindowViewModelP1Tests`, `MainWindowViewModelExportCommandTests`, `EndToEndTests` |
| §11 Operation Monitor | `MainWindowViewModelTests` (`OperationProgressText_InitializesWithIdleDefaults`) |
| §12 Error Handling | `FileScannerOptionsTests`, `ExportServiceTests`, `ExportServiceRetryTests`, `DuplicateDetectionServiceTests`, `FilterServiceTests`, `MainWindowViewModelTests` |
| §13 Configuration Defaults | `FileScannerOptionsTests`, `DuplicateDetectionOptionsTests`, `ExportServiceRetryTests`, `P3MiscTests` |
| §14 Storage Drive Viewer | `USBViewerViewModelTests` · **NEW** `ApplicationStartupTests`, `PageDataContextTests`, `USBDriveCardBindingTests` |
| § UI Resources & Navigation | **NEW** `ResourceLoadingTests`, `ConverterTests`, `PageConstructionTests`, `PageDataContextTests`, `AppViewModelNavigationTests`, `USBDriveCardBindingTests` |
| §14 Non-Functional | `ScanProgressTests`, `FileScanner_ParallelScanTests`, `DuplicateDetectionLargeScaleTests`, `FileAnalysisServiceTests`, `MainWindowViewModelTests` |

---

*This file is auto-maintained. Do not edit the method lists by hand — regenerate from source using the pattern documented in `TESTPLAN.md §7`.*
