param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
$matches = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter 'ScannerPage.xaml' | Where-Object { $_.FullName -notmatch '[\/](bin|obj|\.vs)[\/]' })
if ($matches.Count -ne 1) { throw "Expected one ScannerPage.xaml, found $($matches.Count). No changes made." }
$path = $matches[0].FullName
$original = [IO.File]::ReadAllText($path)
if ($original.Contains('FILEVAULT_TABBED_WORKFLOW_V8')) { throw 'Increment 8 is already installed.' }
[xml]$doc = New-Object System.Xml.XmlDocument
$doc.PreserveWhitespace = $true
try { $doc.LoadXml($original) } catch { throw "Cannot parse ScannerPage.xaml: $($_.Exception.Message)" }
$ns = 'http://schemas.microsoft.com/winfx/2006/xaml/presentation'
$root = $doc.DocumentElement
if ($root.LocalName -ne 'UserControl') { throw 'Expected UserControl root.' }
$scroll = @($root.ChildNodes | Where-Object { $_.NodeType -eq 'Element' -and $_.LocalName -eq 'ScrollViewer' })
if ($scroll.Count -ne 1) { throw 'Expected one root ScrollViewer.' }
$main = @($scroll[0].ChildNodes | Where-Object { $_.NodeType -eq 'Element' -and $_.LocalName -eq 'StackPanel' })
if ($main.Count -ne 1) { throw 'Expected one main StackPanel.' }
$main = $main[0]
function New-Wpf([string]$name) { return $doc.CreateElement($name,$ns) }
function Set-Attr([System.Xml.XmlElement]$el,[string]$name,[string]$value) { $el.SetAttribute($name,$value) }
function New-Text([string]$text,[string]$size,[string]$weight,[string]$colour) {
    $el = New-Wpf 'TextBlock'; Set-Attr $el 'Text' $text; Set-Attr $el 'FontSize' $size
    Set-Attr $el 'FontWeight' $weight; Set-Attr $el 'Foreground' $colour
    Set-Attr $el 'TextWrapping' 'Wrap'; return $el
}
function Add-Heading([System.Xml.XmlElement]$panel,[string]$title,[string]$description) {
    $h = New-Text $title '19' 'SemiBold' '#212529'; Set-Attr $h 'Margin' '0,0,0,6'; [void]$panel.AppendChild($h)
    $p = New-Text $description '12' 'Normal' '#6C757D'; Set-Attr $p 'Margin' '0,0,0,16'; [void]$panel.AppendChild($p)
}
function New-Tab([string]$title,[string]$description,[string]$header) {
    $tab = New-Wpf 'TabItem'; Set-Attr $tab 'Header' $header
    $panel = New-Wpf 'StackPanel'; Set-Attr $panel 'Margin' '12,16,12,12'
    Add-Heading $panel $title $description
    [void]$tab.AppendChild($panel)
    return @{ Tab = $tab; Panel = $panel }
}
# Identify existing cards using the step-heading text inside each direct-child Border.
$cards = @($main.ChildNodes | Where-Object { $_.NodeType -eq 'Element' -and $_.LocalName -eq 'Border' })
if ($cards.Count -lt 6) { throw "Expected at least six step cards; found $($cards.Count). No changes made." }
$byTitle = @{}
foreach ($card in $cards) {
    $texts = @($card.SelectNodes('.//*[local-name()="TextBlock" and @Text]') | ForEach-Object { $_.GetAttribute('Text') })
    foreach ($key in @('Choose Folder','Scan','View Results','Statistics','Batch Copy to Destination','Action')) {
        if ($texts -ccontains $key) {
            if ($byTitle.ContainsKey($key)) { throw "Ambiguous card: $key" }
            $byTitle[$key] = $card
        }
    }
}
foreach ($key in @('Choose Folder','Scan','View Results','Statistics','Batch Copy to Destination','Action')) {
    if (-not $byTitle.ContainsKey($key)) { throw "Cannot locate card: $key. No changes made." }
}
# Move the existing duplicate list content into the third workflow tab.
$resultCard = $byTitle['View Results']
$tabs = @($resultCard.SelectNodes('.//*[local-name()="TabControl"]'))
if ($tabs.Count -ne 1) { throw 'Expected exactly one results TabControl.' }
$resultTabs = $tabs[0]
$duplicateTab = @($resultTabs.ChildNodes | Where-Object { $_.NodeType -eq 'Element' -and $_.LocalName -eq 'TabItem' -and $_.GetAttribute('Header') -eq 'Duplicates Only' })
if ($duplicateTab.Count -ne 1) { throw 'Duplicates Only tab missing.' }
$dupContent = @($duplicateTab[0].ChildNodes | Where-Object { $_.NodeType -eq 'Element' -and $_.LocalName -eq 'StackPanel' })
if ($dupContent.Count -ne 1) { throw 'Duplicates Only content structure changed.' }
# Make the remaining results tab header explicit.
$allTab = @($resultTabs.ChildNodes | Where-Object { $_.NodeType -eq 'Element' -and $_.LocalName -eq 'TabItem' -and $_.GetAttribute('Header') -eq 'All Files' })
if ($allTab.Count -ne 1) { throw 'All Files tab missing.' }
# Build the three workflow tabs, keeping original controls and bindings intact.
$scanTab = New-Tab 'Scan & Discover' 'Select a folder, discover local and cloud placeholders without downloading contents, inspect scan results and export metadata.' '1  Scan & Discover'
$backupTab = New-Tab 'Download & Incremental Backup' 'Copy new and changed files to the selected destination. Monitor storage, progress and diagnostic logs. Cloud-only downloads require a configured genuine provider adapter.' '2  Download & Backup'
$duplicateWorkflow = New-Tab 'Identify & Manage Duplicates' 'Review duplicate groups and their sizes. Duplicate identification and deletion commands remain wherever they are currently exposed; this tab does not add deletion actions.' '3  Manage Duplicates'
$workflow = New-Wpf 'TabControl'
Set-Attr $workflow 'Background' 'Transparent'; Set-Attr $workflow 'BorderThickness' '0'
Set-Attr $workflow 'Margin' '0,0,0,12'
$marker = $doc.CreateComment(' FILEVAULT_TABBED_WORKFLOW_V8: presentation-only grouping; original commands preserved ')
# Remove the duplicate TabItem and move its existing content, not a copy.
[void]$resultTabs.RemoveChild($duplicateTab[0])
[void]$duplicateWorkflow.Panel.AppendChild($dupContent[0])
foreach ($key in @('Choose Folder','Scan','View Results','Statistics','Action')) {
    [void]$scanTab.Panel.AppendChild($byTitle[$key])
}
[void]$backupTab.Panel.AppendChild($byTitle['Batch Copy to Destination'])
[void]$workflow.AppendChild($scanTab.Tab)
[void]$workflow.AppendChild($backupTab.Tab)
[void]$workflow.AppendChild($duplicateWorkflow.Tab)
# Remove leftover whitespace/comments from old step layout, leaving the outer StackPanel.
while ($main.HasChildNodes) { [void]$main.RemoveChild($main.FirstChild) }
[void]$main.AppendChild($marker)
[void]$main.AppendChild($workflow)
# Validate final XML before touching source.
$updated = $doc.OuterXml
$test = New-Object System.Xml.XmlDocument
$test.LoadXml($updated)
foreach ($binding in @('StartScanCommand','BatchCopyCommand','CancelBatchCopyCommand','FileResults','DuplicateGroups','BatchCopySourceDriveMonitor','BatchCopyTargetDriveMonitor')) {
    if (-not $updated.Contains($binding)) { throw "Required binding lost: $binding. No changes made." }
}
$backup = "$path.increment8.bak"
if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $path -Destination $backup }
$settings = New-Object System.Xml.XmlWriterSettings
$settings.Indent = $true
$settings.IndentChars = '    '
$settings.NewLineChars = "`r`n"
$settings.Encoding = New-Object System.Text.UTF8Encoding($true)
$writer = [System.Xml.XmlWriter]::Create($path,$settings)
try { $doc.Save($writer) } finally { $writer.Dispose() }
Write-Host "Updated $path" -ForegroundColor Green
Write-Host "Backup: $backup"
Write-Host 'Increment 8 complete: three workflow tabs, original commands preserved.'
Write-Warning 'This is a UI-only refactor. It does not add duplicate detection commands or authenticated cloud downloads.'
