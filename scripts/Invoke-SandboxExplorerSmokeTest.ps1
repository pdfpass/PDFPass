[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateRange(1, [long]::MaxValue)]
    [long]$PdfPassHwnd,

    [ValidateNotNullOrEmpty()]
    [string]$WinApp
)

$ErrorActionPreference = 'Stop'

if (-not $WinApp) {
    $localWinApp = Join-Path $PSScriptRoot '..\.tools\winappcli\winapp.exe'
    $WinApp = if (Test-Path -LiteralPath $localWinApp -PathType Leaf) { $localWinApp } else { 'winapp' }
}

function Invoke-WinApp {
    $output = & $WinApp @args
    if ($LASTEXITCODE -ne 0) {
        throw "WinApp $($args[0..1] -join ' ') failed (exit $LASTEXITCODE): $output"
    }
    $output
}

function Get-PdfPassWindows {
    Invoke-WinApp ui list-windows --on sandbox -a PDFPass --json | ConvertFrom-Json
}

function Get-CheckboxState($selector, $hwnd) {
    $result = Invoke-WinApp ui get-property $selector -w $hwnd --property ToggleState --on sandbox --json | ConvertFrom-Json
    $state = $result.properties.ToggleState
    if ($state -notin 'On', 'Off') { throw "Could not read checkbox $selector in window $hwnd." }
    $state
}

function Set-CheckboxState($selector, $hwnd, $state) {
    Invoke-WinApp ui invoke $selector -w $hwnd --action "toggle-$($state.ToLowerInvariant())" --on sandbox | Out-Null
    if ((Get-CheckboxState $selector $hwnd) -ne $state) { throw "Could not set checkbox $selector to $state." }
}

function Open-SettingsDialog {
    # InvokePattern blocks until this WinForms modal dialog closes. Click instead.
    Invoke-WinApp ui click btnSettings -w $PdfPassHwnd --on sandbox | Out-Null
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    do {
        $dialog = Get-PdfPassWindows | Where-Object { $_.ownerHwnd -eq $PdfPassHwnd -and $_.isForeground }
        if ($dialog) { return $dialog.hwnd }
        Start-Sleep -Milliseconds 150
    } while ([DateTime]::UtcNow -lt $deadline)
    throw 'PDFPass Settings did not open.'
}

function Close-SettingsDialog($hwnd, [switch]$Save) {
    if ($Save) {
        Invoke-WinApp ui invoke btnOK -w $hwnd --on sandbox | Out-Null
    } else {
        Invoke-WinApp ui send-keys esc -w $hwnd --via post-message --on sandbox | Out-Null
    }
    $deadline = [DateTime]::UtcNow.AddSeconds(5)
    do {
        if (-not (Get-PdfPassWindows | Where-Object { $_.hwnd -eq $hwnd })) { return }
        Start-Sleep -Milliseconds 150
    } while ([DateTime]::UtcNow -lt $deadline)
    throw 'PDFPass Settings did not close.'
}

# Do not start Sandbox or send input unless the supplied window belongs to PDFPass.
$mainWindow = Get-PdfPassWindows | Where-Object { $_.hwnd -eq $PdfPassHwnd -and $_.ownerHwnd -eq 0 }
if (-not $mainWindow) {
    throw "Window $PdfPassHwnd is not a PDFPass main window in Sandbox."
}
if (-not $mainWindow.isForeground) {
    throw 'Bring the PDFPass main window to the foreground in Sandbox before running the smoke test.'
}

$folder = 'PDFPass Reveal Smoke ' + [guid]::NewGuid().ToString('N').Substring(0, 8)
$fileName = "R$([char]0xEA)veal, selected.pdf"
$fixture = [IO.Path]::GetTempFileName()
try {
    # Minimal, unencrypted one-page PDF; ASCII keeps xref offsets equal to string lengths.
    $pdf = [Text.StringBuilder]::new("%PDF-1.4`n")
    $objects = @(
        '<< /Type /Catalog /Pages 2 0 R >>',
        '<< /Type /Pages /Kids [3 0 R] /Count 1 >>',
        '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] >>'
    )
    $offsets = for ($i = 0; $i -lt $objects.Count; $i++) {
        $pdf.Length
        [void]$pdf.Append("$($i + 1) 0 obj`n$($objects[$i])`nendobj`n")
    }
    $xrefStart = $pdf.Length
    [void]$pdf.Append("xref`n0 4`n0000000000 65535 f `n")
    foreach ($offset in $offsets) {
        [void]$pdf.Append(('{0:D10} 00000 n ' -f $offset) + "`n")
    }
    [void]$pdf.Append("trailer`n<< /Size 4 /Root 1 0 R >>`nstartxref`n$xrefStart`n%%EOF`n")
    [IO.File]::WriteAllText($fixture, $pdf.ToString(), [Text.Encoding]::ASCII)
    $transfer = Invoke-WinApp target push sandbox $fixture "$folder/Fixture.pdf" --json | ConvertFrom-Json
} finally {
    Remove-Item -LiteralPath $fixture
}

$testSettings = [ordered]@{
    chkShowFolder = 'On'
    chkRun = 'Off'
    chkPasswordConfirmation = 'Off'
    chkCloseAfterCompletion = 'Off'
    chkOpen = 'Off'
    chkConfirmationDialog = 'Off'
}
$original = [ordered]@{}
$settingsSaved = $false
$explorer = $null
$watermark = Get-CheckboxState cbWatermark $PdfPassHwnd
$destination = Join-Path (Split-Path -Parent $transfer.targetPath) $fileName
try {
    $dialog = Open-SettingsDialog
    try {
        foreach ($box in $testSettings.Keys) {
            $state = Get-CheckboxState $box $dialog
            if ($state -ne $testSettings[$box]) {
                $original[$box] = $state
                Set-CheckboxState $box $dialog $testSettings[$box]
            }
        }
        if ($original.Count) {
            $settingsSaved = $true
            Close-SettingsDialog $dialog -Save
            $dialog = $null
        }
    } finally {
        if ($dialog) { Close-SettingsDialog $dialog }
    }

    if ($watermark -eq 'On') { Set-CheckboxState cbWatermark $PdfPassHwnd Off }
    Invoke-WinApp ui set-value txtInputFile $transfer.targetPath -w $PdfPassHwnd --on sandbox | Out-Null
    Invoke-WinApp ui set-value txtOutputFile $destination -w $PdfPassHwnd --on sandbox | Out-Null
    Invoke-WinApp ui invoke btnPasswordGenerate -w $PdfPassHwnd --on sandbox | Out-Null
    Invoke-WinApp ui wait-for btnEncrypt -w $PdfPassHwnd --property IsEnabled --value True --timeout 5000 --on sandbox | Out-Null
    Invoke-WinApp ui invoke btnEncrypt -w $PdfPassHwnd --on sandbox | Out-Null

    $deadline = [DateTime]::UtcNow.AddSeconds(15)
    do {
        $explorer = Invoke-WinApp ui list-windows --on sandbox -a explorer --json | ConvertFrom-Json |
            Where-Object { $_.className -eq 'CabinetWClass' -and $_.title -like "$folder*" } | Select-Object -First 1
        if ($explorer) { break }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $deadline)
    if (-not $explorer) { throw "Explorer did not open '$folder'. Check PDFPass for an error." }

    Invoke-WinApp ui wait-for $fileName -w $explorer.hwnd --property IsSelected --value True --timeout 5000 --on sandbox | Out-Null
    $selection = & (Join-Path $PSScriptRoot 'Test-SandboxExplorerSelection.ps1') -ExplorerHwnd $explorer.hwnd -ExpectedFileName $fileName -WinApp $WinApp
} finally {
    try {
        if ($settingsSaved) {
            if ($explorer -and -not (Get-PdfPassWindows | Where-Object { $_.hwnd -eq $PdfPassHwnd -and $_.isForeground })) {
                # Only minimize the smoke test's own Explorer window, never unrelated windows.
                Invoke-WinApp ui invoke -w $explorer.hwnd --on sandbox Minimize --type Button | Out-Null
            }
            $dialog = Open-SettingsDialog
            try {
                foreach ($box in $original.Keys) { Set-CheckboxState $box $dialog $original[$box] }
                Close-SettingsDialog $dialog -Save
                $dialog = $null
            } finally {
                if ($dialog) { Close-SettingsDialog $dialog }
            }
        }
    } catch {
        $restore = ($original.Keys | ForEach-Object { "$_=$($original[$_])" }) -join ', '
        throw "Could not restore PDFPass preferences. Restore these values manually: $restore. $($_.Exception.Message)"
    } finally {
        if ($watermark -eq 'On') { Set-CheckboxState cbWatermark $PdfPassHwnd On }
    }
}
$selection
Write-Output "Guest output: $destination"
