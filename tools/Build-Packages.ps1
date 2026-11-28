# Build the supported Unity HUD package. Use -Force to replace an existing archive.
[CmdletBinding()]
param([switch] $Force)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectRoot = Join-Path $repoRoot 'overlay-hud'
$project = Join-Path $projectRoot 'OverlayHUD.csproj'
$iconPath = Join-Path $projectRoot 'package-flat/icon.png'
$nativeTemplate = Join-Path $projectRoot 'package-native'
function Assert-File([string] $Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Required file not found: $Path"
    }
    if ((Get-Item -LiteralPath $Path).Length -eq 0) {
        throw "Required file is empty: $Path"
    }
}

function Assert-OutputAvailable([string] $Path) {
    if (Test-Path -LiteralPath $Path) {
        if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
            throw "Output path is not a file: $Path"
        }
        if (-not $Force) {
            throw "Output already exists: $Path. Use -Force to replace the archive."
        }
    }
}

function New-FlatArchive([string] $Stage, [string] $Destination, [string[]] $Names) {
    # Explicit entries avoid directory records, wildcard leakage, and a leading ./.
    $archive = [System.IO.Compression.ZipFile]::Open(
        $Destination, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in $Names) {
            $source = Join-Path $Stage $name
            Assert-File $source
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $source, $name, [System.IO.Compression.CompressionLevel]::Optimal)
        }
    }
    finally {
        $archive.Dispose()
    }
    $archive = [System.IO.Compression.ZipFile]::OpenRead($Destination)
    try {
        $actual = @($archive.Entries | ForEach-Object { $_.FullName })
        $difference = @(Compare-Object -ReferenceObject $Names -DifferenceObject $actual -CaseSensitive)
        if ($actual.Count -ne $Names.Count -or $difference.Count -ne 0) {
            throw "Unexpected ZIP entries in $Destination : $($actual -join ', ')"
        }
    }
    finally {
        $archive.Dispose()
    }
}

$manifest = Get-Content -LiteralPath (Join-Path $nativeTemplate 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
[xml] $projectXml = Get-Content -LiteralPath $project -Raw
$version = $projectXml.SelectSingleNode('/Project/PropertyGroup/Version').InnerText
if ($manifest.name -cne 'OverlayHUD' -or $manifest.author -cne 'EgorSalad' -or $version -cne $manifest.version_number) {
    throw "Unexpected package identity or version in $nativeTemplate/manifest.json."
}
$output = Join-Path $repoRoot "EgorSalad-OverlayHUD-$version-Native.zip"
Assert-OutputAvailable $output
$runId = [Guid]::NewGuid().ToString('N')
$workRoot = Join-Path $projectRoot "dist/packages/$runId"
$outputDir = Join-Path $workRoot "build/NativeOnly"
$stage = Join-Path $workRoot "stage/NativeOnly"
[void][System.IO.Directory]::CreateDirectory($stage)
# Resolve all paths from the repository, not the caller's working directory.
# The project must exclude all obj/bin/dist trees from default Compile globs.
$intermediate = (Join-Path $projectRoot "obj/NativeOnly/$runId/").Replace('\', '/')
$outputProperty = $outputDir.Replace('\', '/') + '/'
$buildArguments = @(
    'build', $project, '-c', 'Release', '--nologo',
    "-p:NativeOnly=true",
    "-p:BaseIntermediateOutputPath=$intermediate",
    "-p:MSBuildProjectExtensionsPath=$intermediate",
    "-p:OutputPath=$outputProperty",
    '-p:AppendTargetFrameworkToOutputPath=false',
    '-p:AppendRuntimeIdentifierToOutputPath=false'
)
Write-Host "Building the in-game HUD..."
& dotnet @buildArguments | Out-Host
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed for NativeOnly with exit code $LASTEXITCODE. Staging retained: $workRoot"
}
$dll = Join-Path $outputDir 'OverlayHUD.dll'
Assert-File $dll
Copy-Item -LiteralPath $dll -Destination (Join-Path $stage 'OverlayHUD.dll')
Copy-Item -LiteralPath $iconPath -Destination (Join-Path $stage 'icon.png')
Copy-Item -LiteralPath (Join-Path $repoRoot 'CHANGELOG.md') -Destination (Join-Path $stage 'CHANGELOG.md')
Copy-Item -LiteralPath (Join-Path $repoRoot 'LICENSE') -Destination (Join-Path $stage 'LICENSE')
foreach ($name in @('README.md', 'manifest.json', 'THIRD_PARTY_NOTICES.md')) {
    Copy-Item -LiteralPath (Join-Path $nativeTemplate $name) -Destination (Join-Path $stage $name)
}
$entries = @('icon.png', 'manifest.json', 'OverlayHUD.dll', 'README.md', 'CHANGELOG.md', 'LICENSE', 'THIRD_PARTY_NOTICES.md')
$stagedArchive = Join-Path $workRoot ([IO.Path]::GetFileName($output))
New-FlatArchive -Stage $stage -Destination $stagedArchive -Names $entries
[IO.File]::Copy($stagedArchive, $output, $Force.IsPresent)
Write-Host "Created: $output"
