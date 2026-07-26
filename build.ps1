[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",

    [ValidateSet("Build", "Rebuild", "Clean")]
    [string]$Target = "Build",

    [switch]$NoRestore,
    [switch]$Run,
    [switch]$Help
)

$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Show-Usage {
    Write-Host @"
N_m3u8DL-CLI build script

Usage:
  .\build.ps1
  .\build.ps1 -Configuration Debug
  .\build.ps1 -Configuration Release -Target Rebuild
  .\build.ps1 -Configuration Release -Run

Options:
  -Configuration Debug|Release   Build configuration. Default: Release
  -Target        Build|Rebuild|Clean
                                 MSBuild target. Default: Build
  -NoRestore                     Skip NuGet package restore check
  -Run                           Run the generated executable after a successful build
  -Help                          Show this help

If PowerShell blocks script execution, use:
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
"@
}

function Find-MSBuild {
    $command = Get-Command "MSBuild.exe" -ErrorAction SilentlyContinue
    if ($command) {
        return $command.Source
    }

    $vswhereCandidates = @(
        (Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"),
        (Join-Path $env:ProgramFiles "Microsoft Visual Studio\Installer\vswhere.exe")
    ) | Where-Object { $_ -and (Test-Path $_) }

    foreach ($vswhere in $vswhereCandidates) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" 2>$null |
            Select-Object -First 1
        if ($found -and (Test-Path $found)) {
            return $found
        }
    }

    $commonPaths = @(
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
        "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
        "$env:ProgramFiles\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    )

    foreach ($path in $commonPaths) {
        if ($path -and (Test-Path $path)) {
            return $path
        }
    }

    throw "MSBuild was not found. Install Visual Studio with the '.NET desktop development' workload and the .NET Framework 4.6 targeting pack."
}

if ($Help) {
    Show-Usage
    exit 0
}

$rootDirectory = $PSScriptRoot
$solutionPath = Join-Path $rootDirectory "N_m3u8DL-CLI.sln"
$packagesDirectory = Join-Path $rootDirectory "packages"
$projectDirectory = Join-Path $rootDirectory "N_m3u8DL-CLI"
$outputDirectory = Join-Path $projectDirectory ("bin\" + $Configuration)
$executablePath = Join-Path $outputDirectory "N_m3u8DL-CLI.exe"

if (-not (Test-Path $solutionPath)) {
    throw "Solution file not found: $solutionPath"
}

$msbuildPath = Find-MSBuild
Write-Host "Project       : $rootDirectory"
Write-Host "Configuration : $Configuration"
Write-Host "Target        : $Target"
Write-Host "MSBuild       : $msbuildPath"

if (-not $NoRestore -and -not (Test-Path $packagesDirectory)) {
    Write-Step "Restoring NuGet packages"

    $nuget = Get-Command "nuget.exe" -ErrorAction SilentlyContinue
    if ($nuget) {
        & $nuget.Source restore $solutionPath -NonInteractive
        if ($LASTEXITCODE -ne 0) {
            throw "NuGet package restore failed with exit code $LASTEXITCODE."
        }
    }
    else {
        & $msbuildPath $solutionPath "/t:Restore" "/p:RestorePackagesConfig=true" "/v:minimal" "/nologo"
        if ($LASTEXITCODE -ne 0) {
            throw "NuGet package restore failed. Open the solution in Visual Studio and select 'Restore NuGet Packages', or install nuget.exe."
        }
    }
}

Write-Step "$Target $Configuration"

$msbuildArguments = @(
    $solutionPath,
    "/t:$Target",
    "/p:Configuration=$Configuration",
    "/p:Platform=Any CPU",
    "/m",
    "/v:minimal",
    "/nologo"
)

& $msbuildPath $msbuildArguments
$buildExitCode = $LASTEXITCODE

if ($buildExitCode -ne 0) {
    Write-Host "`nBuild failed. Exit code: $buildExitCode" -ForegroundColor Red
    exit $buildExitCode
}

if ($Target -eq "Clean") {
    Write-Host "`nClean completed successfully." -ForegroundColor Green
    exit 0
}

if (-not (Test-Path $executablePath)) {
    throw "MSBuild completed, but the executable was not found: $executablePath"
}

Write-Host "`nBuild completed successfully." -ForegroundColor Green
Write-Host "Output: $executablePath"

$ffmpegPath = Join-Path $outputDirectory "ffmpeg.exe"
if (-not (Test-Path $ffmpegPath)) {
    Write-Warning "ffmpeg.exe was not found in the output directory. Copy ffmpeg.exe next to N_m3u8DL-CLI.exe before running the application."
}

if ($Run) {
    Write-Step "Starting application"
    Start-Process -FilePath $executablePath -WorkingDirectory $outputDirectory
}
