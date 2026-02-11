# Script to create a new release tag and push it to GitHub
# This will trigger the build-and-release workflow automatically

param(
    [Parameter(Mandatory=$true, Position=0)]
    [string]$Version,
    
    [Parameter(Mandatory=$false, Position=1)]
    [string]$Message = ""
)

$ErrorActionPreference = "Stop"

# Function to print colored output
function Write-Info {
    param([string]$Text)
    Write-Host "[INFO] $Text" -ForegroundColor Green
}

function Write-Warning-Custom {
    param([string]$Text)
    Write-Host "[WARNING] $Text" -ForegroundColor Yellow
}

function Write-Error-Custom {
    param([string]$Text)
    Write-Host "[ERROR] $Text" -ForegroundColor Red
}

# Validate version format
if ($Version -notmatch '^\d+\.\d+\.\d+(-[a-zA-Z0-9.]+)?$') {
    Write-Error-Custom "Invalid version format: $Version"
    Write-Host ""
    Write-Host "Expected format: MAJOR.MINOR.PATCH[-PRERELEASE]"
    Write-Host "Examples: 1.0.0, 1.2.3, 2.0.0-beta.1"
    exit 1
}

$Tag = "v$Version"
if ([string]::IsNullOrEmpty($Message)) {
    $Message = "Release $Tag"
}

Write-Info "Creating release $Tag"
Write-Host ""

# Check if working directory is clean
$status = git status --porcelain
if ($status) {
    Write-Warning-Custom "You have uncommitted changes!"
    Write-Host ""
    git status --short
    Write-Host ""
    
    $response = Read-Host "Do you want to commit these changes? (y/n)"
    if ($response -eq 'y' -or $response -eq 'Y') {
        git add .
        git commit -m "Prepare release $Tag"
        Write-Info "Changes committed"
    }
    else {
        Write-Error-Custom "Please commit or stash your changes before creating a release"
        exit 1
    }
}

# Check if tag already exists locally
try {
    git rev-parse $Tag 2>$null | Out-Null
    $tagExists = $true
}
catch {
    $tagExists = $false
}

if ($tagExists) {
    Write-Warning-Custom "Tag $Tag already exists locally"
    $response = Read-Host "Do you want to delete and recreate it? (y/n)"
    if ($response -eq 'y' -or $response -eq 'Y') {
        git tag -d $Tag
        Write-Info "Local tag deleted"
    }
    else {
        Write-Error-Custom "Cancelled"
        exit 1
    }
}

# Check if tag exists remotely
$remoteTags = git ls-remote --tags origin
if ($remoteTags -match "refs/tags/$Tag") {
    Write-Warning-Custom "Tag $Tag already exists on remote"
    $response = Read-Host "Do you want to delete and recreate it? (y/n)"
    if ($response -eq 'y' -or $response -eq 'Y') {
        git push origin ":refs/tags/$Tag"
        Write-Info "Remote tag deleted"
    }
    else {
        Write-Error-Custom "Cancelled"
        exit 1
    }
}

# Update CHANGELOG if it exists
if (Test-Path "CHANGELOG.md") {
    Write-Info "Updating CHANGELOG.md..."
    $content = Get-Content "CHANGELOG.md" -Raw
    
    if ($content -match '\[Unreleased\]') {
        $today = Get-Date -Format "yyyy-MM-dd"
        
        # Replace [Unreleased] with version and date
        $content = $content -replace '\[Unreleased\]', "[$Version] - $today"
        
        # Add new unreleased section
        $lines = $content -split "`n"
        $newContent = @()
        $newContent += $lines[0..3]
        $newContent += ""
        $newContent += "## [Unreleased]"
        $newContent += ""
        $newContent += "### Added"
        $newContent += "### Fixed"
        $newContent += "### Changed"
        $newContent += ""
        $newContent += "---"
        $newContent += ""
        $newContent += $lines[4..($lines.Length-1)]
        
        $newContent -join "`n" | Set-Content "CHANGELOG.md" -NoNewline
        
        git add CHANGELOG.md
        try {
            git commit -m "Update CHANGELOG for $Tag"
            Write-Info "CHANGELOG.md updated"
        }
        catch {
            # Ignore if no changes
        }
    }
    else {
        Write-Warning-Custom "No [Unreleased] section found in CHANGELOG.md"
    }
}

# Create annotated tag
Write-Info "Creating tag $Tag with message: $Message"
git tag -a $Tag -m $Message

# Show what will be pushed
Write-Host ""
Write-Info "Ready to push:"
$currentBranch = git branch --show-current
Write-Host "  Branch: $currentBranch"
Write-Host "  Tag: $Tag"
Write-Host "  Message: $Message"
Write-Host ""

# Confirm before pushing
$response = Read-Host "Push to origin? This will trigger the release workflow (y/n)"
if ($response -ne 'y' -and $response -ne 'Y') {
    Write-Warning-Custom "Tag created locally but not pushed"
    Write-Info "To push later: git push origin $currentBranch && git push origin $Tag"
    exit 0
}

# Push changes and tag
Write-Info "Pushing to origin..."
git push origin $currentBranch
git push origin $Tag

Write-Host ""
Write-Info "✓ Release $Tag created and pushed!"
Write-Host ""
Write-Host "The build-and-release workflow will now:"
Write-Host "  1. Build for multiple platforms (Windows, Linux, macOS)"
Write-Host "  2. Create ZIP archives"
Write-Host "  3. Create a GitHub release with binaries"
Write-Host ""
Write-Host "Monitor progress at:"
Write-Host "  https://github.com/marcoparenzan/BlobBridge/actions"
Write-Host ""
Write-Host "Release will be available at:"
Write-Host "  https://github.com/marcoparenzan/BlobBridge/releases/tag/$Tag"
Write-Host ""
