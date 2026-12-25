<#
.SYNOPSIS
Converts seating plan files of version 1.2 and earlier (Dutch file format) to the current file
format, e.g. exports someone shared before they updated.

.DESCRIPTION
The app converts its own saved data automatically; this is for loose files. The work is done by
"OrchestraSeatingPlan.exe --convert". Run with -Help for all details.

.EXAMPLE
.\convert-files.ps1 "Harmonie oud.json"

.EXAMPLE
.\convert-files.ps1 -App "$HOME\Downloads\OrchestraSeatingPlan-2.0.0-windows-x64.exe" -InPlace .\exports
#>
param(
    # The program to use. Without it the script takes the newest one next to this script, in the
    # current folder or in Downloads.
    [string] $App,
    # Put the converted files in this folder.
    [string] $Output,
    # Replace the files themselves; the originals are kept as <file>.bak.
    [switch] $InPlace,
    # Show the help of the convert command.
    [switch] $Help,
    # Files and folders to convert.
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]] $Paths
)

$ErrorActionPreference = 'Stop'

# Quotes one argument for the Windows command line.
function Quote([string] $arg) {
    if ($arg -notmatch '[\s"]') { return $arg }
    return '"' + ($arg -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
}

if (-not $App) {
    $folders = @($PSScriptRoot, (Get-Location).Path, (Join-Path $HOME 'Downloads'))
    $newest = Get-ChildItem -Path $folders -Filter 'OrchestraSeatingPlan*.exe' -File -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $newest) { Write-Error 'OrchestraSeatingPlan.exe was not found. Give the downloaded program with -App <program>.' }
    $App = $newest.FullName
}

$arguments = @('--convert')
if ($Help) { $arguments += '--help' }
if ($InPlace) { $arguments += '--in-place' }
if ($Output) { $arguments += @('--output', $Output) }
if ($Paths) { $arguments += $Paths }

# The app is a window program, which PowerShell does not wait for by itself.
$process = Start-Process -FilePath $App -ArgumentList (($arguments | ForEach-Object { Quote $_ }) -join ' ') `
    -NoNewWindow -Wait -PassThru
exit $process.ExitCode
