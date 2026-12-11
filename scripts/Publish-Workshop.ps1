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
Creates the Workshop item. Refused when the package already holds a mod_id.txt.

.EXAMPLE
./scripts/Publish-Workshop.ps1 -Tag v1.0.1
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^v\d+\.\d+\.\d+')]
    [string] $Tag,

    [string] $UploaderDir = $env:STS2_MOD_UPLOADER_DIR,

    [string] $PackagePath,

    [switch] $FirstUpload
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path $PSScriptRoot -Parent

if (-not $UploaderDir) {
    throw 'Set -UploaderDir or STS2_MOD_UPLOADER_DIR to the folder that holds ModUploader.exe.'
}
$uploader = Join-Path $UploaderDir 'ModUploader.exe'
if (-not (Test-Path $uploader)) {
    throw "No ModUploader.exe in $UploaderDir."
}

$releaseDir = Join-Path $repoRoot "artifacts/workshop-release/$Tag"
$workspace = Join-Path $releaseDir 'workspace'
if (Test-Path $releaseDir) {
    Remove-Item $releaseDir -Recurse -Force -WhatIf:$false -Confirm:$false
}
New-Item $workspace -ItemType Directory -WhatIf:$false -Confirm:$false | Out-Null

if ($PackagePath) {
    $package = Get-Item $PackagePath
}
else {
    gh release download $Tag --repo HaydenReeve/sts2-cosmetic-vanilla-saves --pattern '*-workshop.zip' --dir $releaseDir
    if ($LASTEXITCODE) { throw "Couldn't download the Workshop package for $Tag." }
    $package = Get-ChildItem $releaseDir -Filter '*-workshop.zip' | Select-Object -First 1
}
Expand-Archive $package.FullName -DestinationPath $workspace -WhatIf:$false -Confirm:$false

$modId = Join-Path $workspace 'mod_id.txt'
if ($FirstUpload -and (Test-Path $modId)) {
    throw "The $Tag package already has a Workshop item ID. Upload without -FirstUpload."
}
if (-not $FirstUpload -and -not (Test-Path $modId)) {
    throw "The $Tag package has no mod_id.txt, so the upload would create a second Workshop item. Pass -FirstUpload only for the very first upload."
}

if (-not $PSCmdlet.ShouldProcess("Steam Workshop", "Upload $Tag")) {
    Write-Output "Prepared the $Tag upload in $workspace."
    return
}

# Steam reads steam_appid.txt from the working folder, so run the uploader from its own folder.
Push-Location $UploaderDir
try {
    & $uploader upload -w $workspace
    if ($LASTEXITCODE) { throw "The upload failed; see mod-uploader.log in $UploaderDir." }
    & $uploader status -w $workspace
}
finally {
    Pop-Location
}

if ($FirstUpload) {
    Copy-Item $modId (Join-Path $repoRoot 'assets/workshop/mod_id.txt')
    Write-Output 'Wrote assets/workshop/mod_id.txt. Commit it so later releases update the same Workshop item.'
}
