
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot

# Locate MSBuild from Visual Studio 2026
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"

$msbuild = & $vswhere -latest `
    -requires Microsoft.Component.MSBuild `
    -find "MSBuild\Current\Bin\MSBuild.exe" |
    Select-Object -First 1

if (-not $msbuild) {
    throw "Visual Studio MSBuild not found."
}

$nativeProject = Join-Path $root "DLL\WindowPlacement\WindowPlacement.vcxproj"
$appProject = Join-Path $root "APP\APP.csproj"

# 1. Build the native DLL first
& $msbuild $nativeProject `
    /restore `
    /t:Build `
    /p:Configuration=$Configuration `
    /p:Platform=x64 `
    /m

if ($LASTEXITCODE -ne 0) {
    throw "Native DLL build failed."
}

# 2. Copy the newly built DLL into the app
$dll = Join-Path $root "DLL\WindowPlacement\x64\$Configuration\WindowPlacement.dll"

if (-not (Test-Path $dll)) {
    throw "Native DLL not found at $dll. Check OutDir in the C++ project."
}

Copy-Item $dll (Join-Path $root "APP\WindowPlacement.dll") -Force

# 3. Build the WinUI application
& $msbuild $appProject `
    /restore `
    /t:Build `
    /p:Configuration=$Configuration `
    /p:Platform=x64 `
    /p:RuntimeIdentifier=win-x64 `
    /m

if ($LASTEXITCODE -ne 0) {
    throw "WinUI build failed."
}

Write-Host "Screenshader build succeeded."
