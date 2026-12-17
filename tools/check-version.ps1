<#
.SYNOPSIS
    Fails when the version in MatikaHrou.csproj is not higher than on the base branch
    or when CHANGELOG.md has no section for it.

.EXAMPLE
    ./tools/check-version.ps1 -BaseRef origin/main
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$BaseRef
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$csprojPath = 'MatikaHrou.csproj'

function Get-ProjectVersion([string]$xmlText, [string]$label) {
    [xml]$xml = $xmlText
    $node = $xml.SelectSingleNode('//Version')
    if (-not $node) { throw "No <Version> in $csprojPath ($label)." }
    $parsed = $null
    if (-not [version]::TryParse($node.InnerText.Trim(), [ref]$parsed)) {
        throw "Version '$($node.InnerText)' in $csprojPath ($label) is not in the form MAJOR.MINOR.PATCH."
    }
    return $parsed
}

$headVersion = Get-ProjectVersion (Get-Content -LiteralPath $csprojPath -Raw) 'this PR'

# The first PR adds the project, so the base branch may not have the csproj (or a <Version>) yet.
# Windows PowerShell 5.1 treats native stderr as an error under 'Stop', so relax it for git show.
$ErrorActionPreference = 'Continue'
$baseXml = (& git show "${BaseRef}:$csprojPath" 2>$null) -join "`n"
$gitExit = $LASTEXITCODE
$ErrorActionPreference = 'Stop'
if ($gitExit -ne 0 -or -not $baseXml) {
    $baseVersion = [version]'0.0.0'
    Write-Host "No $csprojPath on $BaseRef, comparing against $baseVersion."
} else {
    [xml]$baseDoc = $baseXml
    if ($baseDoc.SelectSingleNode('//Version')) {
        $baseVersion = Get-ProjectVersion $baseXml $BaseRef
    } else {
        $baseVersion = [version]'0.0.0'
        Write-Host "No <Version> in $csprojPath on $BaseRef, comparing against $baseVersion."
    }
}

Write-Host "Base ($BaseRef): $baseVersion"
Write-Host "This PR:        $headVersion"

if ($headVersion -le $baseVersion) {
    # Patch is the default bump; a new feature raises minor, a breaking change major.
    $suggested = '{0}.{1}.{2}' -f $baseVersion.Major, $baseVersion.Minor, ($baseVersion.Build + 1)
    $msg = "Version must be higher than $baseVersion. Raise <Version> in $csprojPath (patch bump: $suggested; new feature = minor, breaking change = major)."
    if ($env:GITHUB_ACTIONS) { Write-Host "::error file=$csprojPath::$msg" }
    throw $msg
}

# CHANGELOG.md must describe the new version.
$changelogPath = 'CHANGELOG.md'
$changelog = if (Test-Path -LiteralPath $changelogPath) { Get-Content -LiteralPath $changelogPath -Raw } else { '' }
$heading = '## [{0}]' -f $headVersion
if (-not $changelog.Contains($heading)) {
    $msg = "$changelogPath has no section '$heading'. Describe the changes of this PR there."
    if ($env:GITHUB_ACTIONS) { Write-Host "::error file=$changelogPath::$msg" }
    throw $msg
}

Write-Host 'Version check passed.'
# git show above may have left a non-zero $LASTEXITCODE (no csproj on base), which the
# GitHub Actions pwsh wrapper would turn into a failure. The check passed, so exit cleanly.
exit 0
