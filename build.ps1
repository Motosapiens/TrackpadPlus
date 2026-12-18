# Builds TrackpadPlus.exe and the installer with the C# compiler that ships with Windows (.NET Framework 4.8).
# No SDK needed. Output: bin\TrackpadPlus.exe and dist\TrackpadPlus-Setup-<version>.exe
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$version = '1.0.0'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icon = "$root\assets\TrackpadPlus.ico"
if (-not (Test-Path $icon)) { & "$root\assets\make-icon.ps1" -Out $icon }
New-Item -ItemType Directory -Force "$root\bin", "$root\dist" | Out-Null

$common = @('/nologo', '/platform:x64', '/optimize+', '/codepage:65001',
    "/win32manifest:$root\app.manifest", "/win32icon:$icon",
    '/r:System.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')

& $csc @common /target:winexe "/out:$root\bin\TrackpadPlus.exe" (Get-ChildItem "$root\src\*.cs").FullName
if ($LASTEXITCODE -ne 0) { throw "app build failed" }
Write-Host "built $root\bin\TrackpadPlus.exe"

$setup = "$root\dist\TrackpadPlus-Setup-$version.exe"
& $csc @common /target:winexe "/out:$setup" "/resource:$root\bin\TrackpadPlus.exe,TrackpadPlus.exe" "$root\setup\Setup.cs"
if ($LASTEXITCODE -ne 0) { throw "setup build failed" }
Write-Host "built $setup"

# Release folder: everything needed to share one version.
$rel = "$root\release\TrackpadPlus-$version"
if (Test-Path $rel) { Remove-Item -Recurse -Force $rel }
New-Item -ItemType Directory -Force $rel | Out-Null
Copy-Item $setup $rel
Copy-Item "$root\LICENSE" "$rel\LICENSE.txt"
Copy-Item "$root\release-docs\*.txt" $rel
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
$setupName = Split-Path $setup -Leaf
Set-Content -Encoding ascii "$rel\SHA256SUMS.txt" "$hash  $setupName"

$zip = "$root\release\TrackpadPlus-$version.zip"
if (Test-Path $zip) { Remove-Item -Force $zip }
Compress-Archive -Path "$rel\*" -DestinationPath $zip
$zipHash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()

$notes = @"
## TrackpadPlus $version

โปรแกรมเสริมสำหรับ Apple Magic Trackpad บน Windows: ลากด้วยสามนิ้ว, gesture 3/4 นิ้วกำหนดเอง, แบตในถาด, มุมมองนิ้วสด
Companion app for the Apple Magic Trackpad on Windows: three finger drag, custom 3/4-finger gestures, tray battery, live finger view.

ใช้กับทัชแพดโน้ตบุ๊กแบบ Precision Touchpad ได้ด้วย / Also works with laptop Precision Touchpads.

**Magic Trackpad ต้องติดตั้งไดรเวอร์ [MagicTrackpad2ForWindows](https://github.com/vitoplantamura/MagicTrackpad2ForWindows) ก่อน และต้องไม่มี Magic Utilities**
**Magic Trackpad requires the [MagicTrackpad2ForWindows](https://github.com/vitoplantamura/MagicTrackpad2ForWindows) driver. Magic Utilities must not be installed.**

### ดาวน์โหลด / Download
- ``$setupName``: ไฟล์ติดตั้ง / installer (Windows 10/11 x64, no admin)
- ``TrackpadPlus-$version.zip``: ไฟล์ติดตั้งพร้อมคู่มือ / installer with guides

ไฟล์ยังไม่ได้เซ็นชื่อดิจิทัล ถ้าขึ้น SmartScreen ให้กด More info > Run anyway
Not code-signed: on the SmartScreen prompt choose More info > Run anyway.

### SHA-256
``````
$hash  $setupName
$zipHash  TrackpadPlus-$version.zip
``````

ไม่ได้เกี่ยวข้องกับ Apple Inc. / Not affiliated with Apple Inc. MIT License.
"@
Set-Content -Encoding utf8 "$root\release\RELEASE-NOTES-$version.md" $notes
Write-Host "release ready: $rel and $zip"
