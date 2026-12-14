param(
    [string]$ScrcpyZip = "D:\KFGJ\cache\downloads\scrcpy-win64-v5.1.zip"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dotnet = "D:\KFGJ\dotnet\dotnet.exe"
$makensis = "D:\KFGJ\Tauri\tools\NSIS\makensis.exe"

$env:NUGET_PACKAGES = "D:\KFGJ\cache\nuget"
$env:DOTNET_CLI_HOME = "D:\KFGJ\cache\dotnet-home"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

$build = Join-Path $root "build"
$publish = Join-Path $build "publish"
$dist = Join-Path $build "dist"
$appDir = Join-Path $dist "app"
$scrcpyDir = Join-Path $dist "scrcpy"

Write-Host "[1/3] publish client"
if (Test-Path $publish) { Remove-Item -Recurse -Force $publish }
& $dotnet publish (Join-Path $root "src\ScrcpyLauncher\ScrcpyLauncher.csproj") `
    -c Release -r win-x64 --self-contained `
    -o $publish /p:DebugType=None /p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Write-Host "[2/3] assemble dist"
# 结束由上次构建产物启动的 adb server，避免文件占用
Get-Process adb -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and $_.Path.StartsWith($dist, [StringComparison]::OrdinalIgnoreCase) } |
    Stop-Process -Force -ErrorAction SilentlyContinue
if (Test-Path $dist) { Remove-Item -Recurse -Force $dist }
New-Item -ItemType Directory -Force $appDir, $scrcpyDir | Out-Null
Copy-Item "$publish\*" $appDir -Recurse -Force

if (-not (Test-Path $ScrcpyZip)) { throw "scrcpy zip not found: $ScrcpyZip" }
$tmp = Join-Path $build "scrcpy-tmp"
if (Test-Path $tmp) { Remove-Item -Recurse -Force $tmp }
Expand-Archive -Path $ScrcpyZip -DestinationPath $tmp -Force
$inner = Get-ChildItem $tmp -Directory | Select-Object -First 1
if (-not $inner) { throw "unexpected scrcpy zip layout" }
Copy-Item "$($inner.FullName)\*" $scrcpyDir -Recurse -Force
Remove-Item -Recurse -Force $tmp

Write-Host "[3/3] build installer"
& $makensis -INPUTCHARSET UTF8 (Join-Path $root "installer\installer.nsi")
if ($LASTEXITCODE -ne 0) { throw "makensis failed" }

$setup = Join-Path $dist "ScrcpyLauncher-Setup-1.0.0.exe"
if (-not (Test-Path $setup)) { throw "installer not generated" }
Write-Host "done: $setup"
