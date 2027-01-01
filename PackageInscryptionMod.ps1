
param(
    [switch]$SkipBuild,
    [string]$GameDir,
    [string]$BepInExDir
)

$ErrorActionPreference = "Stop"

# Project configuration
$ProjectName = "InscryptionTotemChallenges"
$ProjectRoot = $PSScriptRoot
$ProjectFile = Join-Path $ProjectRoot "$ProjectName/$ProjectName.csproj"
$BuildConfig = "Release"

# Package source files
$ManifestPath = Join-Path $ProjectRoot "manifest.json"
$ReadmePath = Join-Path $ProjectRoot "README.md"
$IconPath = Join-Path $ProjectRoot "icon.png"

# Build output
$DllPath = Join-Path $ProjectRoot "$ProjectName/bin/$BuildConfig/netstandard2.0/$ProjectName.dll"

# Packaging directories
$DistDir = Join-Path $ProjectRoot "dist"
$StageDir = Join-Path $DistDir "staging"
$PluginsDir = Join-Path $StageDir "plugins"

Write-Host "`n=== $ProjectName Packaging ===" -ForegroundColor Cyan

# Validate source files
$RequiredFiles = @(
    $ProjectFile,
    $ManifestPath,
    $ReadmePath,
    $IconPath
)

foreach ($File in $RequiredFiles) {
    if (-not (Test-Path -LiteralPath $File)) {
        throw "Required file not found: $File"
    }
}

# Read manifest metadata
$Manifest = Get-Content -LiteralPath $ManifestPath -Raw |
    ConvertFrom-Json

if ([string]::IsNullOrWhiteSpace($Manifest.name) -or
    [string]::IsNullOrWhiteSpace($Manifest.version_number)) {
    throw "Manifest is missing name or version_number."
}

$PackageName = "$($Manifest.name)-$($Manifest.version_number)"
$PackageName = $PackageName -replace '[^a-zA-Z0-9._-]', '-'
$ZipPath = Join-Path $DistDir "$PackageName.zip"

# Validate icon dimensions and format
$IconBytes = [System.IO.File]::ReadAllBytes($IconPath)

$PngSignature = [byte[]](137, 80, 78, 71, 13, 10, 26, 10)

if ($IconBytes.Length -lt 24) {
    throw "Icon file is too small to be a valid PNG."
}

for ($i = 0; $i -lt 8; $i++) {
    if ($IconBytes[$i] -ne $PngSignature[$i]) {
        throw "Icon must be a PNG file."
    }
}

$IconWidth = [int](
    $IconBytes[16] * 16777216 +
    $IconBytes[17] * 65536 +
    $IconBytes[18] * 256 +
    $IconBytes[19]
)

$IconHeight = [int](
    $IconBytes[20] * 16777216 +
    $IconBytes[21] * 65536 +
    $IconBytes[22] * 256 +
    $IconBytes[23]
)

if ($IconWidth -ne 256 -or $IconHeight -ne 256) {
    throw "Thunderstore icon must be exactly 256x256. Found ${IconWidth}x${IconHeight}."
}

# Build release DLL
if (-not $SkipBuild) {
    Write-Host "`nBuilding Release..." -ForegroundColor Yellow

    $BuildArgs = @(
        "build",
        $ProjectFile,
        "--configuration",
        $BuildConfig
    )

    if ($GameDir) {
        $BuildArgs += "-p:GameDir=$GameDir"
    }

    if ($BepInExDir) {
        $BuildArgs += "-p:BepInExDir=$BepInExDir"
    }

    & dotnet @BuildArgs

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed."
    }
}

if (-not (Test-Path -LiteralPath $DllPath)) {
    throw "Release DLL not found: $DllPath"
}

# Recreate staging directory
Write-Host "`nPreparing package..." -ForegroundColor Yellow

if (Test-Path -LiteralPath $StageDir) {
    Remove-Item -LiteralPath $StageDir -Recurse -Force
}

New-Item -ItemType Directory -Path $PluginsDir -Force |
    Out-Null

# Copy package metadata
Copy-Item -LiteralPath $ManifestPath -Destination $StageDir
Copy-Item -LiteralPath $ReadmePath -Destination $StageDir
Copy-Item -LiteralPath $IconPath -Destination $StageDir

# Copy plugin DLL
Copy-Item -LiteralPath $DllPath -Destination $PluginsDir

# Remove previous archive
if (Test-Path -LiteralPath $ZipPath) {
    Remove-Item -LiteralPath $ZipPath -Force
}

# Create ZIP with package contents at archive root
Write-Host "`nCreating archive..." -ForegroundColor Yellow

Compress-Archive `
    -Path "$StageDir\*" `
    -DestinationPath $ZipPath `
    -CompressionLevel Optimal `
    -Force

Write-Host "`nPackaging complete!" -ForegroundColor Green
Write-Host "Package: $ZipPath"
Write-Host "Contents:"
Get-ChildItem -LiteralPath $StageDir -Recurse |
    ForEach-Object {
        Write-Host "  $($_.FullName.Substring($StageDir.Length + 1))"
    }

