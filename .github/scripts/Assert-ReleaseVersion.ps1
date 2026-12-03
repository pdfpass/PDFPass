param(
    [Parameter(Mandatory)]
    [version] $Version
)

$ErrorActionPreference = 'Stop'
$releasesUrl = "$env:GITHUB_API_URL/repos/$env:GITHUB_REPOSITORY/releases"
$token = ConvertTo-SecureString $env:GH_TOKEN -AsPlainText
$latest = Invoke-RestMethod -Uri "$releasesUrl/latest" -Authentication Bearer -Token $token

$latestVersion = $null
$latestTag = [string]$latest.tag_name
if ($latestTag -cnotmatch '\Av?[0-9]+\.[0-9]+\.[0-9]+(?:\.[0-9]+)?\z' -or
    ![version]::TryParse($latestTag.TrimStart('v'), [ref]$latestVersion)) {
    throw "Cannot compare against GitHub's Latest release tag '$latestTag'."
}

# Treat X.Y.Z and X.Y.Z.0 as the same numeric version.
$requested = [version]::new($Version.Major, $Version.Minor, $Version.Build, 0)
$minimum = [version]::new($latestVersion.Major, $latestVersion.Minor, $latestVersion.Build, [Math]::Max(0, $latestVersion.Revision))
if ($requested -le $minimum) {
    throw "Release $Version must be greater than GitHub's Latest release ($latestTag)."
}

# GitHub can label an older release as Latest. Reject an already used release version too.
$existing = Invoke-RestMethod -Uri "$releasesUrl/tags/$Version" -Authentication Bearer -Token $token -SkipHttpErrorCheck -StatusCodeVariable status
if ($status -eq 200) {
    throw "Release $Version already exists: $($existing.html_url). GitHub's Latest release is $latestTag."
}
if ($status -ne 404) {
    throw "Could not check whether release $Version already exists (HTTP $status)."
}

Write-Host "Release $Version is newer than GitHub's Latest release ($latestTag)."
