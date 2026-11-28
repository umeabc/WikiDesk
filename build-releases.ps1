param(
    [string]$DotnetPath = "C:\Users\Administrator\.dotnet\dotnet.exe"
)

$ErrorActionPreference = "Stop"
if (-not (Test-Path $DotnetPath)) {
    $DotnetPath = "dotnet"
}

$RepoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$AppProj = Join-Path $RepoRoot "src\WikiDesk.App\WikiDesk.App.csproj"
$DistRoot = Join-Path $RepoRoot "dist"

$NoRuntimeDir = Join-Path $DistRoot "win-x64-no-runtime"
$WithRuntimeDir = Join-Path $DistRoot "win-x64-with-runtime"

if (Test-Path $DistRoot) {
    Remove-Item -Recurse -Force $DistRoot
}
New-Item -ItemType Directory -Force -Path $NoRuntimeDir, $WithRuntimeDir | Out-Null

Write-Host "==> [1/2] Publishing Lightweight Edition (Framework-Dependent / No Runtime)..."
& $DotnetPath publish $AppProj `
    -c Release `
    -r win-x64 `
    --self-contained false `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none `
    --nologo `
    -o $NoRuntimeDir

Remove-Item (Join-Path $NoRuntimeDir "*.xml") -ErrorAction SilentlyContinue

# Helper launcher for machines where .NET 10 is installed in %USERPROFILE%\.dotnet instead of C:\Program Files\dotnet
$LauncherContent = @"
@echo off
if not exist "C:\Program Files\dotnet\host\fxr" (
    if exist "%USERPROFILE%\.dotnet\dotnet.exe" (
        set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
    )
)
start "" "%~dp0WikiDesk.exe" %*
"@
Set-Content -Path (Join-Path $NoRuntimeDir "Run-WikiDesk.cmd") -Value $LauncherContent -Encoding ASCII

Write-Host "==> [2/2] Publishing Standalone Edition (Self-Contained / Includes .NET 10 Runtime)..."
& $DotnetPath publish $AppProj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    --nologo `
    -o $WithRuntimeDir

Remove-Item (Join-Path $WithRuntimeDir "*.xml") -ErrorAction SilentlyContinue

$Version = ([xml](Get-Content $AppProj)).Project.PropertyGroup.Version | Select-Object -First 1
$NoRuntimeZip = Join-Path $DistRoot "WikiDesk-v$Version-win-x64-no-runtime.zip"
$WithRuntimeZip = Join-Path $DistRoot "WikiDesk-v$Version-win-x64-with-runtime.zip"

Compress-Archive -Path (Join-Path $NoRuntimeDir "*") -DestinationPath $NoRuntimeZip -Force
Compress-Archive -Path (Join-Path $WithRuntimeDir "*") -DestinationPath $WithRuntimeZip -Force

Write-Host "`n==> Build Summary:"
Get-ChildItem -Recurse $DistRoot -File | Select-Object @{Name="RelativePath";Expression={$_.FullName.Substring($DistRoot.Length + 1)}}, @{Name="SizeMB";Expression={[math]::Round($_.Length / 1MB, 2)}} | Format-Table -AutoSize
