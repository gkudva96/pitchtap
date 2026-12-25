# Builds PitchTap for Windows, on Windows. Needs Zig (winget install -e --id zig.zig) to compile the pitch library;
# the app itself uses the C# compiler that comes with Windows. With Inno Setup installed it also makes the installer.
#   powershell -ExecutionPolicy Bypass -File windows\build.ps1 [-SelfTest]
# The result is in windows\build. -Zig and -Iscc take a full path if a tool isn't found by itself.
param([switch]$SelfTest, [string]$Version = '0.1.0', [string]$Zig = 'zig', [string]$Iscc = '',
      [string]$Feed = 'https://raw.githubusercontent.com/gkudva96/pitchtap/main/appcast-windows.xml')
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path $PSScriptRoot
$out = Join-Path $PSScriptRoot 'build'
$tools = Join-Path $PSScriptRoot '.tools'
$vendor = "$root\mac\Sources\CStretch"
New-Item -ItemType Directory -Force $out, $tools | Out-Null
function Check($what) { if ($LASTEXITCODE) { throw "$what failed (exit code $LASTEXITCODE)" } }

# 1. The pitch library, shared with the Mac app
if (!(Get-Command $Zig -ErrorAction SilentlyContinue)) {
    throw 'Zig was not found. Install it with "winget install -e --id zig.zig", then open a new terminal.'
}
& $Zig c++ -target x86_64-windows-gnu -shared -O3 -s -std=c++17 -I "$vendor\include" -I "$vendor\vendor" `
    "$PSScriptRoot\native\ptstretch.cpp" -o "$out\ptstretch.dll"
Check 'Building ptstretch.dll'

# 2. WinSparkle, for updates
$ws = '0.9.4'
$wsDir = "$tools\WinSparkle-$ws"
if (!(Test-Path "$wsDir\x64\Release\WinSparkle.dll")) {
    $zip = "$tools\winsparkle.zip"
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -UseBasicParsing "https://github.com/vslavik/winsparkle/releases/download/v$ws/WinSparkle-$ws.zip" -OutFile $zip
    if ((Get-FileHash $zip).Hash -ne '6037df37fc263bd1650a1c4949681a9d40ffe991d01f35892a406cb5d103c976') { throw 'WinSparkle: wrong checksum' }
    Expand-Archive $zip $tools -Force
}
Copy-Item "$wsDir\x64\Release\WinSparkle.dll" $out -Force

# 3. Licences, version and icon
Copy-Item "$root\LICENSE" "$out\LICENSE.txt" -Force
$utf8 = New-Object Text.UTF8Encoding $false
$licences = @(Get-ChildItem "$vendor\vendor\signalsmith-*\LICENSE.txt") + @(Get-ChildItem "$wsDir\COPYING*")
$text = foreach ($f in $licences) { "`n===== $($f.Directory.Name)/$($f.Name) =====`n" + [IO.File]::ReadAllText($f.FullName) }
[IO.File]::WriteAllText("$out\THIRD-PARTY.txt", ($text -join ''), $utf8)
# The public half of the update key: the app only accepts installers signed with the private half.
[IO.File]::WriteAllText("$out\BuildInfo.cs", @"
[assembly: System.Reflection.AssemblyVersion("$Version.0")]
namespace PitchTap
{
    static class BuildInfo
    {
        public const string Version = "$Version";
        public const string Feed = "$Feed";
        public const string PublicKey = "ies9AQHkZ/G1HD1cR+8TJDaZuYkNf1m6J7zPX3pLUfI=";
    }
}
"@, $utf8)
Add-Type -AssemblyName System.Drawing
$logo = [Drawing.Image]::FromFile("$root\design\logo-1024.png")
$sizes = 16, 32, 48, 256
$frames = foreach ($n in $sizes) {
    $bitmap = New-Object Drawing.Bitmap $n, $n
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.DrawImage($logo, 0, 0, $n, $n); $g.Dispose()
    $png = New-Object IO.MemoryStream
    $bitmap.Save($png, [Drawing.Imaging.ImageFormat]::Png); $bitmap.Dispose()
    , $png.ToArray()
}
$logo.Dispose()
$ico = New-Object IO.BinaryWriter ([IO.File]::Create("$out\app.ico"))
foreach ($v in 0, 1, $sizes.Count) { $ico.Write([uint16]$v) }
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $side = [byte]($sizes[$i] % 256)
    $ico.Write($side); $ico.Write($side); $ico.Write([uint16]0); $ico.Write([uint16]1); $ico.Write([uint16]32)
    $ico.Write([uint32]$frames[$i].Length); $ico.Write([uint32]$offset)
    $offset += $frames[$i].Length
}
foreach ($f in $frames) { $ico.Write([byte[]]$f) }
$ico.Close()

# 4. The app
$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$net\csc.exe" /nologo /utf8output /codepage:65001 /optimize /platform:x64 /target:winexe "/win32icon:$out\app.ico" "/out:$out\PitchTap.exe" `
    "/r:$net\WPF\PresentationFramework.dll" "/r:$net\WPF\PresentationCore.dll" "/r:$net\WPF\WindowsBase.dll" `
    /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "$PSScriptRoot\src\*.cs" "$out\BuildInfo.cs"
Check 'Building PitchTap.exe'
"Built $out\PitchTap.exe"

# 5. The installer, if Inno Setup is there
if (!$Iscc) {
    $found = @(Get-Command iscc -ErrorAction SilentlyContinue | ForEach-Object { $_.Source }) +
        @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" | Where-Object { Test-Path $_ })
    if ($found) { $Iscc = $found[0] }
}
if ($Iscc) {
    Copy-Item "$PSScriptRoot\installer.iss" $out -Force
    & $Iscc /Qp "/DVersion=$Version" "$out\installer.iss"
    Check 'Building the installer'
    "Built $out\PitchTap-Setup.exe"
} else { 'Inno Setup was not found, so no installer was made.' }

if ($SelfTest) {
    $p = Start-Process "$out\PitchTap.exe" '--selftest', 'selftest.txt' -WorkingDirectory $out -PassThru -Wait
    Get-Content "$out\selftest.txt" -Encoding UTF8
    exit $p.ExitCode
}
