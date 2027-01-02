$ErrorActionPreference = 'Stop'
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
$srcDir = Join-Path $scriptDir 'src'
$distDir = Join-Path $rootDir 'dist'
$icoPath = Join-Path $scriptDir 'assets\AeroGate.ico'
$xrayBin = Join-Path $rootDir '1-Extension-PC\core\bin\xray.exe'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $csc)) { throw "C# compiler not found at $csc" }
if (-not (Test-Path $xrayBin)) { throw "xray.exe not found at $xrayBin" }
if (-not (Test-Path $icoPath)) { throw "AeroGate.ico not found at $icoPath" }
New-Item -ItemType Directory -Path $distDir -Force | Out-Null

# Pack xray.exe into compressed zip resource
$tmpDir = Join-Path $env:TEMP 'aerogate_pc_build_res'
if (Test-Path $tmpDir) { Remove-Item $tmpDir -Recurse -Force }
New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null
Copy-Item -Path $xrayBin -Destination (Join-Path $tmpDir 'xray.exe') -Force
$resZip = Join-Path $env:TEMP 'aerogate_xray_core_res.zip'
if (Test-Path $resZip) { Remove-Item $resZip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($tmpDir, $resZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Remove-Item $tmpDir -Recurse -Force

$outExe = Join-Path $distDir 'AeroGateVPN-PC.exe'
$sources = @(
    (Join-Path $srcDir 'Models.cs'),
    (Join-Path $srcDir 'Strings.cs'),
    (Join-Path $srcDir 'WindowsNetwork.cs'),
    (Join-Path $srcDir 'FlagRenderer.cs'),
    (Join-Path $srcDir 'ThemeManager.cs'),
    (Join-Path $srcDir 'XrayEngine.cs'),
    (Join-Path $srcDir 'MainForm.cs'),
    (Join-Path $srcDir 'Program.cs')
)

& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    "/win32icon:$icoPath" `
    "/out:$outExe" `
    "/resource:$resZip,XrayCore.zip" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:System.Net.Http.dll /r:System.Web.Extensions.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    @sources

$code = $LASTEXITCODE
Remove-Item $resZip -Force -ErrorAction SilentlyContinue
if ($code -ne 0) { throw "Compilation failed with exit code $code" }

$fi = Get-Item $outExe
Write-Host ("BUILD_OK: {0} ({1} MB)" -f $fi.FullName, [math]::Round($fi.Length / 1MB, 2))
