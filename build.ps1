[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [switch]$Install,

    [switch]$Package,

    [string]$GameRoot = 'D:\Games\steamapps\common\VolcanoPrincess'
)

$ErrorActionPreference = 'Stop'

$projectRoot = $PSScriptRoot
$projectFile = Join-Path $projectRoot 'VolcanoPrincessHelper.csproj'
$compiler = 'C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe'
$pluginFile = Join-Path $projectRoot "bin\$Configuration\VolcanoPrincessHelper.dll"

if (-not (Test-Path $compiler)) {
    throw "The Visual Studio Roslyn compiler was not found at: $compiler"
}

if (-not (Test-Path $GameRoot)) {
    throw "The Volcano Princess game directory was not found: $GameRoot. Supply its location with -GameRoot."
}

$outputDirectory = Join-Path $projectRoot "bin\$Configuration"
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null

$references = @(
    (Join-Path $projectRoot '_dependencies\BepInEx\BepInEx\core\BepInEx.dll'),
    (Join-Path $projectRoot '_dependencies\BepInEx\BepInEx\core\0Harmony.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\Assembly-CSharp.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\UnityEngine.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\UnityEngine.CoreModule.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\UnityEngine.IMGUIModule.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\UnityEngine.UIModule.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\UnityEngine.InputLegacyModule.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\UnityEngine.TextRenderingModule.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\UnityEngine.UI.dll'),
    (Join-Path $gameRoot 'VolcanoPrincess_Data\Managed\netstandard.dll')
)

foreach ($reference in $references) {
    if (-not (Test-Path $reference)) {
        throw "Required compile reference was not found: $reference"
    }
}

$compilerArguments = @(
    '/nologo',
    '/target:library',
    '/langversion:7.3',
    '/codepage:65001',
    '/deterministic+',
    "/out:$pluginFile",
    $(if ($Configuration -eq 'Release') { '/optimize+' } else { '/optimize-' })
)

foreach ($reference in $references) {
    $compilerArguments += "/reference:$reference"
}

foreach ($entry in ([xml](Get-Content $projectFile -Raw)).Project.ItemGroup.Compile) {
    if ($entry.Include) {
        $compilerArguments += (Get-ChildItem -File (Join-Path $projectRoot $entry.Include)).FullName
    }
}

& $compiler @compilerArguments
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE."
}

if (-not (Test-Path $pluginFile)) {
    throw "Build completed but did not produce: $pluginFile"
}

Write-Host "Built: $pluginFile"

if ($Package) {
    $version = Select-String -Path (Join-Path $projectRoot 'Plugin.cs') -Pattern 'const string PluginVersion = "(\d+\.\d+\.\d+)";'
    if (-not $version) { throw 'Cannot determine the plugin version.' }
    $name = 'VolcanoPrincessHelper-v' + $version.Matches[0].Groups[1].Value
    $archive = Join-Path $projectRoot "dist\$name.zip"
    New-Item -Type Directory -Force -Path (Split-Path $archive) | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::Open("$archive.tmp", 'Create')
    try {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $pluginFile,
            'BepInEx/plugins/VolcanoPrincessHelper/VolcanoPrincessHelper.dll') | Out-Null
    } finally {
        $zip.Dispose()
    }
    Move-Item -Force -LiteralPath "$archive.tmp" -Destination $archive
    Write-Host "Packaged: $archive"
}

if ($Install) {
    if (Get-Process -Name VolcanoPrincess -ErrorAction SilentlyContinue) {
        throw 'Close Volcano Princess before installing the helper.'
    }
    $bepInExCore = Join-Path $gameRoot 'BepInEx\core\BepInEx.dll'
    if (-not (Test-Path $bepInExCore)) {
        throw "BepInEx is not installed at '$gameRoot'. Install BepInEx 5 x64 first, launch the game once, then rerun with -Install."
    }

    $destination = Join-Path $gameRoot 'BepInEx\plugins\VolcanoPrincessHelper'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Copy-Item $pluginFile (Join-Path $destination 'VolcanoPrincessHelper.dll') -Force
    Write-Host "Installed: $(Join-Path $destination 'VolcanoPrincessHelper.dll')"
}