param(
    # Also pack the deployed mod into Make/<mod>-<version>.zip.
    [switch]$Zip
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$modName = 'ShieldsWithRanged'
$version = '1.7'
$configuration = 'Release'
$project = Join-Path $PSScriptRoot "$modName.csproj"

$gameRoot = (& dotnet msbuild $project -nologo "-property:Configuration=$configuration" -getProperty:RimWorldDir | Out-String).Trim()
if ($LASTEXITCODE -ne 0 -or !$gameRoot) {
    throw 'Could not resolve RimWorldDir from the project.'
}

$modsRoot = Join-Path $gameRoot 'Mods'
$versionFile = Join-Path $gameRoot 'Version.txt'
if (!(Test-Path -LiteralPath $modsRoot -PathType Container) -or
    !(Test-Path -LiteralPath $versionFile -PathType Leaf) -or
    (Get-Content -LiteralPath $versionFile -Raw) -notmatch "^$([regex]::Escape($version))\.") {
    throw "RimWorld $version with a Mods directory was not found at '$gameRoot'. Set RIMWORLD_DIR to select another installation."
}

$modsRoot = (Resolve-Path -LiteralPath $modsRoot).Path
$destination = Join-Path $modsRoot $modName
if ($destination -eq $PSScriptRoot) {
    throw 'Run this script from the source repository outside the Mods directory.'
}

$aboutFile = 'About/About.xml'
[xml]$sourceAbout = Get-Content -LiteralPath (Join-Path $PSScriptRoot $aboutFile) -Raw
if (Test-Path -LiteralPath $destination) {
    if ((Get-Item -LiteralPath $destination -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "The existing mod at '$destination' is a link. Remove it first."
    }
    [xml]$installedAbout = Get-Content -LiteralPath (Join-Path $destination $aboutFile) -Raw
    if ($installedAbout.ModMetaData.packageId -ne $sourceAbout.ModMetaData.packageId) {
        throw "The existing mod at '$destination' has a different package ID."
    }
}

& dotnet build $project --configuration $configuration --nologo "-property:RimWorldDir=$gameRoot"
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE."
}

$sourceVersion = Join-Path $PSScriptRoot $version
$assembly = Join-Path $sourceVersion "Assemblies/$modName.dll"
if (!(Test-Path -LiteralPath $assembly -PathType Leaf)) {
    throw "Missing build output at '$assembly'."
}

# Start clean so files deleted from the source do not stay in the installed mod.
if (Test-Path -LiteralPath $destination) {
    # The game writes the Workshop ID here on first upload. Keep it, or the next upload creates a new item.
    $workshopIdFile = 'About/PublishedFileId.txt'
    $installedId = Join-Path $destination $workshopIdFile
    $sourceId = Join-Path $PSScriptRoot $workshopIdFile
    if ((Test-Path -LiteralPath $installedId) -and !(Test-Path -LiteralPath $sourceId)) {
        Copy-Item -LiteralPath $installedId -Destination $sourceId
        Write-Host "Saved the Workshop ID to $sourceId. Commit this file."
    }
    Remove-Item -LiteralPath $destination -Recurse -Force
}

$installedVersion = Join-Path $destination $version
$installedAssemblies = Join-Path $installedVersion 'Assemblies'
New-Item -ItemType Directory -Path $installedAssemblies -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'About') -Destination $destination -Recurse -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'loadFolders.xml') -Destination $destination -Force

$runtimeFolders = @('Defs', 'Languages', 'Patches', 'Textures', 'Sounds')
foreach ($folder in $runtimeFolders) {
    $rootContent = Join-Path $PSScriptRoot $folder
    if (Test-Path -LiteralPath $rootContent -PathType Container) {
        Copy-Item -LiteralPath $rootContent -Destination $destination -Recurse -Force
    }

    $versionedContent = Join-Path $sourceVersion $folder
    if (Test-Path -LiteralPath $versionedContent -PathType Container) {
        Copy-Item -LiteralPath $versionedContent -Destination $installedVersion -Recurse -Force
    }
}

Copy-Item -LiteralPath $assembly -Destination $installedAssemblies -Force
Write-Host "Deployed $modName ($configuration) to $destination."

if ($Zip) {
    $makeRoot = Join-Path $PSScriptRoot 'Make'
    New-Item -ItemType Directory -Path $makeRoot -Force | Out-Null
    $zipPath = Join-Path $makeRoot "$modName-$($sourceAbout.ModMetaData.modVersion).zip"
    if (Test-Path -LiteralPath $zipPath) {
        Remove-Item -LiteralPath $zipPath -Force
    }
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::Open($zipPath, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in Get-ChildItem -LiteralPath $destination -Recurse -File) {
            # Windows PowerShell would write backslashes, which break the zip on Linux and macOS.
            $entryName = $modName + $file.FullName.Substring($destination.Length).Replace('\', '/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entryName) | Out-Null
        }
    }
    finally {
        $archive.Dispose()
    }
    Write-Host "Created $zipPath."
}
