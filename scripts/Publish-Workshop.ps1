#requires -Version 7
<#
.SYNOPSIS
Uploads a published GitHub release of Cosmetic Vanilla Saves to the Steam Workshop.

.DESCRIPTION
Downloads the release's Workshop package, then runs MegaCrit's mod uploader on it and
prints the upload's review status. Steam must be running and signed in.

The package carries mod_id.txt, so every upload updates the same Workshop item. Only the
first upload creates the item; pass -FirstUpload for that one, then commit the new
assets/workshop/mod_id.txt that this script writes.

.PARAMETER Tag
The release tag to upload, such as v1.0.0.

.PARAMETER UploaderDir
The folder that holds ModUploader.exe. Defaults to the STS2_MOD_UPLOADER_DIR environment variable.

.PARAMETER PackagePath
Uses a local Workshop package zip in place of the release download, such as one from a dry run.

.PARAMETER FirstUpload
Creates the Workshop item as private, and writes its ID to assets/workshop/mod_id.txt as soon as
the upload succeeds. Refused when the package, the clone, or an earlier workspace for the tag
already holds an item ID.

.PARAMETER PrepareOnly
Downloads and unpacks the package, then stops before the upload.

.EXAMPLE
./scripts/Publish-Workshop.ps1 -Tag v1.0.1
#>
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^v\d+\.\d+\.\d+')]
    [string] $Tag,

    [string] $UploaderDir = $env:STS2_MOD_UPLOADER_DIR,

    [string] $PackagePath,

    [switch] $FirstUpload,

    [switch] $PrepareOnly
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path $PSScriptRoot -Parent

if (-not $UploaderDir) {
    throw 'Set -UploaderDir or STS2_MOD_UPLOADER_DIR to the folder that holds ModUploader.exe.'
}
$UploaderDir = (Resolve-Path $UploaderDir).Path
$uploader = Join-Path $UploaderDir 'ModUploader.exe'
if (-not (Test-Path $uploader)) {
    throw "No ModUploader.exe in $UploaderDir."
}

$committedModId = Join-Path $repoRoot 'assets/workshop/mod_id.txt'
$releaseDir = Join-Path $repoRoot "artifacts/workshop-release/$Tag"
$workspace = Join-Path $releaseDir 'workspace'
$modId = Join-Path $workspace 'mod_id.txt'

if ($FirstUpload -and (Test-Path $committedModId)) {
    throw 'assets/workshop/mod_id.txt already holds a Workshop item ID. Upload without -FirstUpload.'
}
if ($FirstUpload -and (Test-Path $modId)) {
    throw "An earlier upload of $Tag created Workshop item $((Get-Content $modId -Raw).Trim()). Copy $modId to assets/workshop/mod_id.txt and commit it."
}
if (Test-Path $releaseDir) {
    Remove-Item $releaseDir -Recurse -Force
}
New-Item $workspace -ItemType Directory | Out-Null

if ($PackagePath) {
    $package = Get-Item $PackagePath
}
else {
    Push-Location $repoRoot
    try {
        gh release download $Tag --pattern '*-workshop.zip' --dir $releaseDir
        if ($LASTEXITCODE) { throw "Couldn't download the Workshop package for $Tag." }
    }
    finally {
        Pop-Location
    }
    $package = Get-ChildItem $releaseDir -Filter '*-workshop.zip' | Select-Object -First 1
}
Expand-Archive $package.FullName -DestinationPath $workspace

if ($FirstUpload -and (Test-Path $modId)) {
    throw "The $Tag package already has a Workshop item ID. Upload without -FirstUpload."
}
if (-not $FirstUpload -and -not (Test-Path $modId)) {
    # A release cut before the ID was committed: take the ID from the clone.
    if (-not (Test-Path $committedModId)) {
        throw "Neither the $Tag package nor assets/workshop/mod_id.txt has a Workshop item ID, so the upload would create a second Workshop item. Pass -FirstUpload only for the very first upload."
    }
    Copy-Item $committedModId $modId
}

if ($FirstUpload) {
    # Create the item private, whatever Steam's default visibility is.
    $config = Join-Path $workspace 'workshop.json'
    $settings = Get-Content $config -Raw | ConvertFrom-Json -AsHashtable
    $settings['visibility'] = 'private'
    $settings | ConvertTo-Json -Depth 10 | Set-Content $config -Encoding utf8NoBOM
}

if ($PrepareOnly) {
    Write-Output "Prepared the $Tag upload in $workspace."
    return
}

# Steam reads steam_appid.txt from the working folder, so run the uploader from its own folder.
Push-Location $UploaderDir
try {
    $uploadOutput = ''
    & $uploader upload -w $workspace | Tee-Object -Variable uploadOutput
    if ($LASTEXITCODE) {
        # The uploader creates the item before it uploads, and names the item ID in its output.
        if ($FirstUpload -and ("$uploadOutput" -match 'with item ID (\d+)')) {
            Set-Content $committedModId $Matches[1]
            throw "The upload failed after creating Workshop item $($Matches[1]). Wrote its ID to assets/workshop/mod_id.txt; rerun without -FirstUpload."
        }
        throw "The upload failed. Before any retry, check My Workshop Files on Steam for a new item, and write its ID to assets/workshop/mod_id.txt if there is one."
    }

    if ($FirstUpload) {
        Copy-Item $modId $committedModId
        Write-Output 'Wrote assets/workshop/mod_id.txt. Commit it so later releases update the same Workshop item.'
    }

    # Prints the review state, and the broken rule when MegaCrit doesn't approve the upload.
    & $uploader status -w $workspace
}
finally {
    Pop-Location
}
