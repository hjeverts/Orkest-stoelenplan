<#
.SYNOPSIS
Converts seating plan files of version 1.2 and earlier (Dutch file format) to the file
format of version 1.3 and later, e.g. exports someone shared before they updated.

.DESCRIPTION
The app converts its own saved data automatically; this is for loose files. The work is
done by "OrkestStoelenplan.exe --convert".

Without options "plan.json" becomes "plan-converted.json" and a folder "data" becomes
"data-converted\". Run with -Help for all details.

.EXAMPLE
.\convert-files.ps1 "Harmonie oud.json"

.EXAMPLE
.\convert-files.ps1 -App "$HOME\Downloads\OrkestStoelenplan-1.3.0-win-x64.exe" -InPlace .\exports
#>
param(
    # The OrkestStoelenplan program to use. Without it the script looks on the PATH, next to
    # this script, in the current folder, in Downloads and for a build in this repository.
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
$repo = Split-Path -Parent $PSScriptRoot

# Whether a program knows --convert (version 1.3 and later). A release file carries its
# version in its name (OrkestStoelenplan-1.3.0-win-x64.exe). Otherwise the program is asked
# for its help text; an older version does not know --convert and opens its window instead,
# so it is closed again after a few seconds.
function Test-Converter([string] $path) {
    if ((Split-Path -Leaf $path) -match '^OrkestStoelenplan-(\d+\.\d+\.\d+)-') {
        return [version] $Matches[1] -ge [version] '1.3.0'
    }

    $help = New-TemporaryFile
    try {
        $process = Start-Process -FilePath $path -ArgumentList '--convert --help' -NoNewWindow -PassThru `
            -RedirectStandardOutput $help.FullName
        if (-not $process.WaitForExit(15000)) {
            $process.Kill()
            return $false
        }
        return (Get-Content -Raw $help.FullName) -match '--convert \[options\]'
    } finally {
        Remove-Item $help.FullName -ErrorAction SilentlyContinue
    }
}

function Find-App {
    $candidates = @()
    $onPath = Get-Command 'OrkestStoelenplan.exe' -ErrorAction SilentlyContinue
    if ($onPath) { $candidates += Get-Item $onPath.Source }

    $folders = @($PSScriptRoot, (Get-Location).Path, (Join-Path $HOME 'Downloads'))
    $found = foreach ($folder in $folders) {
        Get-ChildItem -Path $folder -Filter 'OrkestStoelenplan*.exe' -File -ErrorAction SilentlyContinue
    }
    $found += Get-ChildItem -Path (Join-Path $repo 'publish'), (Join-Path $repo 'src\OrchestraSeating.Desktop\bin') `
        -Filter 'OrkestStoelenplan.exe' -File -Recurse -ErrorAction SilentlyContinue
    $candidates += $found | Sort-Object LastWriteTime -Descending

    foreach ($candidate in $candidates | Select-Object -Unique -Property FullName) {
        if (Test-Converter $candidate.FullName) { return $candidate.FullName }
        Write-Host "Skipping $($candidate.FullName): this version cannot convert files (it is older than 1.3)."
    }
    return $null
}

# Quotes one argument for the Windows command line.
function Quote([string] $arg) {
    if ($arg -notmatch '[\s"]') { return $arg }
    return '"' + ($arg -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
}

$arguments = @('--convert')
if ($Help) { $arguments += '--help' }
if ($InPlace) { $arguments += '--in-place' }
if ($Output) { $arguments += @('--output', $Output) }
$arguments += $Paths

if ($App) {
    if (-not (Test-Path $App -PathType Leaf)) { Write-Error "'$App' does not exist." }
    if (-not (Test-Converter $App)) { Write-Error "'$App' cannot convert files; use version 1.3 or later." }
} else {
    $App = Find-App
}

if (-not $App) {
    if ((Get-Command dotnet -ErrorAction SilentlyContinue) -and (Test-Path (Join-Path $repo 'src\OrchestraSeating.Desktop'))) {
        Write-Host 'Running the converter from source (this takes a moment)...'
        & dotnet run --project (Join-Path $repo 'src\OrchestraSeating.Desktop') -v quiet -- @arguments
        exit $LASTEXITCODE
    }
    Write-Error 'No OrkestStoelenplan.exe of version 1.3 or later found. Give the downloaded program with -App <program>.'
}

# The app is a Windows (GUI) program, so wait for it explicitly; with -NoNewWindow it writes
# its output to this console.
$process = Start-Process -FilePath $App -ArgumentList (($arguments | ForEach-Object { Quote $_ }) -join ' ') `
    -NoNewWindow -Wait -PassThru
exit $process.ExitCode
