[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$ExplorerHwnd,

    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$ExpectedFileName,

    [ValidateNotNullOrEmpty()]
    [string]$WinApp
)

$ErrorActionPreference = 'Stop'

if (-not $WinApp) {
    $localWinApp = Join-Path $PSScriptRoot '..\.tools\winappcli\winapp.exe'
    $WinApp = if (Test-Path -LiteralPath $localWinApp -PathType Leaf) { $localWinApp } else { 'winapp' }
}

$json = & $WinApp ui get-property $ExpectedFileName -w $ExplorerHwnd --property IsSelected --on sandbox --json
if ($LASTEXITCODE -ne 0) {
    throw "WinApp could not query Explorer window $ExplorerHwnd (exit $LASTEXITCODE)."
}

$result = $json | ConvertFrom-Json
if ($result.element.type -ne 'ListItem' -or $result.element.name -cne $ExpectedFileName) {
    throw "Explorer window $ExplorerHwnd did not return the exact file item '$ExpectedFileName'."
}
if ([string]$result.properties.IsSelected -ne 'True') {
    throw "'$ExpectedFileName' is not selected in Explorer window $ExplorerHwnd."
}

Write-Output "PASS: '$ExpectedFileName' is selected in Explorer window $ExplorerHwnd."
