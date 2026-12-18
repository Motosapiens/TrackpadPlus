# Builds the Microsoft Store package dist\TrackpadPlus-<version>.msix (unsigned: the Store signs it).
#   powershell -ExecutionPolicy Bypass -File build-msix.ps1                 build the .msix
#   powershell -ExecutionPolicy Bypass -File build-msix.ps1 -RegisterForTest  also install the unpacked layout
#                                                                             (needs Windows Developer Mode)
# Needs makeappx.exe and makepri.exe: from an installed Windows SDK, or from the
# Microsoft.Windows.SDK.BuildTools NuGet package unpacked into tools\sdk-buildtools.
param([switch]$RegisterForTest)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
. "$root\store\identity.ps1"
$version = (Select-String -Path "$root\build.ps1" -Pattern "^\`$version = '(.+)'").Matches[0].Groups[1].Value
$pkgVersion = "$version.0"   # the Store requires the fourth number to be 0

function Find-Tool([string]$name) {
    $roots = @("$root\tools\sdk-buildtools", "${env:ProgramFiles(x86)}\Windows Kits\10\bin")
    foreach ($r in $roots) {
        if (-not (Test-Path $r)) { continue }
        $hit = Get-ChildItem $r -Recurse -Filter $name -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending | Select-Object -First 1
        if ($hit) { return $hit.FullName }
    }
    throw "$name not found. Install the Windows SDK, or unpack the Microsoft.Windows.SDK.BuildTools NuGet package into tools\sdk-buildtools."
}
$makeappx = Find-Tool 'makeappx.exe'
$makepri = Find-Tool 'makepri.exe'

# 1. app exe
& "$root\build.ps1" | Out-Null
if ($Identity.Publisher -like '*00000000-0000-0000-0000-000000000000*') {
    Write-Warning "store\identity.ps1 still has placeholder values; fine for a local test, not for the Store."
}

# 2. layout in a short path (makeappx and GDI+ dislike very long paths)
$work = Join-Path $env:TEMP 'TrackpadPlus-msix'
$layout = Join-Path $work 'layout'
if (Test-Path $work) { Remove-Item -Recurse -Force $work }
New-Item -ItemType Directory -Force "$layout\Assets" | Out-Null
# run the SDK tools from a short path too: from deep folders they fail to load their DLLs
robocopy (Split-Path $makeappx) "$work\bt" /E /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "copying SDK tools failed" }
$makeappx = "$work\bt\makeappx.exe"
$makepri = "$work\bt\makepri.exe"
Copy-Item "$root\bin\TrackpadPlus.exe" $layout
# \\?\ prefix: some asset names push the project path past 260 characters
foreach ($f in [IO.Directory]::GetFiles("\\?\$root\store\Assets", '*.png')) {
    [IO.File]::Copy($f, (Join-Path "$layout\Assets" ([IO.Path]::GetFileName($f))), $true)
}
Copy-Item "$root\LICENSE" "$layout\LICENSE.txt"
$manifest = Get-Content -Raw -Encoding UTF8 "$root\store\AppxManifest.template.xml"
$values = @{ Version = $pkgVersion } + $Identity
foreach ($k in $values.Keys) { $manifest = $manifest.Replace("{{$k}}", [Security.SecurityElement]::Escape($values[$k])) }
if ($manifest -match '\{\{') { throw "unfilled placeholder in AppxManifest" }
[IO.File]::WriteAllText("$layout\AppxManifest.xml", $manifest, (New-Object Text.UTF8Encoding $false))

# 3. resources.pri, so Windows can pick Square44x44Logo.scale-200.png etc. for "Square44x44Logo.png"
& $makepri createconfig /cf "$work\priconfig.xml" /dq en-US /pv 10.0.0 /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw "makepri createconfig failed" }
& $makepri new /pr $layout /cf "$work\priconfig.xml" /mn "$layout\AppxManifest.xml" /of "$layout\resources.pri" /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw "makepri new failed" }

# 4. pack
$msix = "$root\dist\TrackpadPlus-$version.msix"
New-Item -ItemType Directory -Force "$root\dist" | Out-Null
& $makeappx pack /d $layout /p "$work\out.msix" /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed" }
Copy-Item "$work\out.msix" $msix -Force
Write-Host "built $msix ($pkgVersion, $($Identity.Name))"

if ($RegisterForTest) {
    # Developer Mode lets Windows install an unpacked, unsigned layout for testing.
    Add-AppxPackage -Register "$layout\AppxManifest.xml" -ForceApplicationShutdown
    Write-Host "registered for test: start TrackpadPlus from the Start menu. Remove with: Get-AppxPackage $($Identity.Name) | Remove-AppxPackage"
}
