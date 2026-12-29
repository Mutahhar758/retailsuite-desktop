<#
.SYNOPSIS
    Automated .NET 10 ClickOnce publish and release script for RetailSuite Desktop ERP.

.DESCRIPTION
    1. Increments <ApplicationRevision> in ERP/ERP.csproj (or uses provided -Revision).
    2. Updates AssemblyFileVersion & AssemblyInformationalVersion in ERP/Properties/AssemblyInfo.cs
       (preserves AssemblyVersion to avoid breaking ClickOnce subscriptions).
    3. Publishes the .NET 10 ClickOnce app using ClickOnceProfile.pubxml into ERP/publish.
    4. Optionally copies publish output to a server directory (e.g. \\server\share or D:\...).
    5. Optionally commits & pushes version files (skip with -NoPush).
#>

param(
    [Parameter(Mandatory = $false)]
    [int]$Revision = 0,

    [Parameter(Mandatory = $false)]
    [string]$ServerDir = "",

    [Parameter(Mandatory = $false)]
    [switch]$NoPush
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

Write-Host "=================================================" -ForegroundColor Cyan
Write-Host " RetailSuite Desktop (.NET 10) - Publish Script  " -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan

# 1. Locate MSBuild (required for ClickOnce publish target on .NET 10)
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = $null
if (Test-Path $vswhere) {
    $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe | Select-Object -First 1
}
if (-not $msbuild) {
    $candidates = @(
        "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { $msbuild = $c; break }
    }
}

$csprojPath = "ERP\ERP.csproj"
$assemblyInfoPath = "ERP\Properties\AssemblyInfo.cs"

if (-not (Test-Path $csprojPath)) {
    throw "Project file '$csprojPath' not found!"
}

# 2. Determine Version
[xml]$proj = Get-Content $csprojPath
$currentRev = [int]($proj.Project.PropertyGroup | Where-Object { $_.ApplicationRevision -ne $null } | Select-Object -First 1).ApplicationRevision
$newRev = if ($Revision -gt 0) { $Revision } else { $currentRev + 1 }
$version = "1.0.0.$newRev"
Write-Host "Updating version: 1.0.0.$currentRev -> $version" -ForegroundColor Yellow

$content = Get-Content $csprojPath -Raw
$content = $content -replace "<ApplicationRevision>\d+</ApplicationRevision>", "<ApplicationRevision>$newRev</ApplicationRevision>"
Set-Content -Path $csprojPath -Value $content -Encoding UTF8

if (Test-Path $assemblyInfoPath) {
    $infoContent = Get-Content $assemblyInfoPath -Raw
    $infoContent = $infoContent -replace '(?m)^\[assembly:\s*AssemblyFileVersion\("[^"]+"\)', "[assembly: AssemblyFileVersion(`"$version`")"
    if ($infoContent -match 'AssemblyInformationalVersion') {
        $infoContent = $infoContent -replace '(?m)^\[assembly:\s*AssemblyInformationalVersion\("[^"]+"\)', "[assembly: AssemblyInformationalVersion(`"$version`")"
    } else {
        $infoContent += "`r`n[assembly: System.Reflection.AssemblyInformationalVersion(`"$version`")]`r`n"
    }
    Set-Content -Path $assemblyInfoPath -Value $infoContent -Encoding UTF8
    Write-Host "Updated AssemblyFileVersion and AssemblyInformationalVersion to $version" -ForegroundColor Green
}

# 3. Publish .NET 10 ClickOnce
Write-Host "`nPublishing .NET 10 ClickOnce application..." -ForegroundColor Cyan
if ($msbuild) {
    Write-Host "Using MSBuild: $msbuild" -ForegroundColor Green
    & $msbuild $csprojPath /restore /target:Publish /p:Configuration=Release /p:PublishProfile=ClickOnceProfile /p:GenerateManifests=true /p:ApplicationRevision=$newRev /p:ApplicationVersion=$version /p:UpdateRequired=true /p:MinimumRequiredVersion=$version /v:m
} else {
    Write-Host "MSBuild not found, using dotnet publish..." -ForegroundColor Yellow
    dotnet publish $csprojPath -c Release -p:PublishProfile=ClickOnceProfile -p:ApplicationRevision=$newRev -p:ApplicationVersion=$version -p:UpdateRequired=true -p:MinimumRequiredVersion=$version
}

if ($LASTEXITCODE -ne 0) {
    throw "Publish failed with exit code $LASTEXITCODE"
}

$clickOnceOut = "ERP\bin\Release\net10.0-windows\win-x64\publish"
if (-not (Test-Path "$clickOnceOut\setup.exe")) {
    throw "ClickOnce output '$clickOnceOut\setup.exe' was not found!"
}
Write-Host "Publish succeeded! Files generated in $clickOnceOut\" -ForegroundColor Green

# 4. Optional Server Directory Copy
if ($ServerDir -and $ServerDir.Trim() -ne "") {
    Write-Host "`nCopying publish files to server: $ServerDir" -ForegroundColor Cyan
    if (-not (Test-Path $ServerDir)) { New-Item -ItemType Directory -Force -Path $ServerDir | Out-Null }
    Copy-Item -Path "$clickOnceOut\*" -Destination $ServerDir -Recurse -Force
    Write-Host "Files copied to server destination successfully." -ForegroundColor Green
}

# 5. Optional Git Commit & Push
if (-not $NoPush) {
    Write-Host "`nCommitting and pushing to GitHub..." -ForegroundColor Cyan
    git add $csprojPath $assemblyInfoPath
    git commit -m "chore(release): bump desktop version to $version"
    git push origin master
    Write-Host "Pushed version bump ($version) to GitHub master." -ForegroundColor Green
} else {
    Write-Host "`nSkipped git push (-NoPush specified)." -ForegroundColor Yellow
}

Write-Host "`nAll steps completed successfully! Version: $version" -ForegroundColor Green
