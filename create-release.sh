#!/bin/bash
# Script to create a new release tag and push it to GitHub
# This will trigger the build-and-release workflow automatically

set -e  # Exit on error

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Function to print colored output
print_info() {
    echo -e "${GREEN}[INFO]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Check if version argument is provided
if [ -z "$1" ]; then
    print_error "Version number required!"
    echo ""
    echo "Usage: $0 <version> [message]"
    echo ""
    echo "Examples:"
    echo "  $0 1.0.0"
    echo "  $0 1.0.0 'Initial release with custom parameters'"
    echo "  $0 1.1.0-beta.1 'Beta release for testing'"
    echo ""
    echo "Version format: MAJOR.MINOR.PATCH[-PRERELEASE]"
    echo "  - MAJOR: Breaking changes (e.g., 2.0.0)"
    echo "  - MINOR: New features (e.g., 1.1.0)"
    echo "  - PATCH: Bug fixes (e.g., 1.0.1)"
    echo "  - PRERELEASE: alpha, beta, rc (e.g., 1.0.0-beta.1)"
    exit 1
fi

VERSION=$1
TAG="v${VERSION}"
MESSAGE="${2:-Release ${TAG}}"

# Validate version format
if ! [[ $VERSION =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[a-zA-Z0-9.]+)?$ ]]; then
    print_error "Invalid version format: $VERSION"
    echo "Expected format: MAJOR.MINOR.PATCH[-PRERELEASE]"
    echo "Examples: 1.0.0, 1.2.3, 2.0.0-beta.1"
    exit 1
fi

print_info "Creating release ${TAG}"
echo ""

# Check if working directory is clean
if ! git diff-index --quiet HEAD --; then
    print_warning "You have uncommitted changes!"
    echo ""
    git status --short
    echo ""
    read -p "Do you want to commit these changes? (y/n) " -n 1 -r
    echo ""
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        git add .
        git commit -m "Prepare release ${TAG}"
        print_info "Changes committed"
    else
        print_error "Please commit or stash your changes before creating a release"
        exit 1
    fi
fi

# Check if tag already exists locally
if git rev-parse "$TAG" >/dev/null 2>&1; then
    print_warning "Tag ${TAG} already exists locally"
    read -p "Do you want to delete and recreate it? (y/n) " -n 1 -r
    echo ""
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        git tag -d "$TAG"
        print_info "Local tag deleted"
    else
        print_error "Cancelled"
        exit 1
    fi
fi

# Check if tag exists remotely
if git ls-remote --tags origin | grep -q "refs/tags/${TAG}"; then
    print_warning "Tag ${TAG} already exists on remote"
    read -p "Do you want to delete and recreate it? (y/n) " -n 1 -r
    echo ""
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        git push origin ":refs/tags/${TAG}"
        print_info "Remote tag deleted"
    else
        print_error "Cancelled"
        exit 1
    fi
fi

# Update CHANGELOG if it exists
if [ -f "CHANGELOG.md" ]; then
    print_info "Updating CHANGELOG.md..."
    # Add release date to unreleased section
    TODAY=$(date +%Y-%m-%d)
    if grep -q "\[Unreleased\]" CHANGELOG.md; then
        # Replace [Unreleased] with version and date
        sed -i.bak "s/\[Unreleased\]/\[$VERSION\] - $TODAY/" CHANGELOG.md
        rm -f CHANGELOG.md.bak
        
        # Add new unreleased section at the top
        TEMP_FILE=$(mktemp)
        {
            head -n 4 CHANGELOG.md
            echo ""
            echo "## [Unreleased]"
            echo ""
            echo "### Added"
            echo "### Fixed"
            echo "### Changed"
            echo ""
            echo "---"
            echo ""
            tail -n +5 CHANGELOG.md
        } > "$TEMP_FILE"
        mv "$TEMP_FILE" CHANGELOG.md
        
        git add CHANGELOG.md
        git commit -m "Update CHANGELOG for ${TAG}" || true
        print_info "CHANGELOG.md updated"
    else
        print_warning "No [Unreleased] section found in CHANGELOG.md"
    fi
fi

# Create annotated tag
print_info "Creating tag ${TAG} with message: ${MESSAGE}"
git tag -a "$TAG" -m "$MESSAGE"

# Show what will be pushed
echo ""
print_info "Ready to push:"
echo "  Branch: $(git branch --show-current)"
echo "  Tag: ${TAG}"
echo "  Message: ${MESSAGE}"
echo ""

# Confirm before pushing
read -p "Push to origin? This will trigger the release workflow (y/n) " -n 1 -r
echo ""
if [[ ! $REPLY =~ ^[Yy]$ ]]; then
    print_warning "Tag created locally but not pushed"
    print_info "To push later: git push origin main && git push origin ${TAG}"
    exit 0
fi

# Push changes and tag
print_info "Pushing to origin..."
git push origin $(git branch --show-current)
git push origin "$TAG"

echo ""
print_info "✓ Release ${TAG} created and pushed!"
echo ""
echo "The build-and-release workflow will now:"
echo "  1. Build for multiple platforms (Windows, Linux, macOS)"
echo "  2. Create ZIP archives"
echo "  3. Create a GitHub release with binaries"
echo ""
echo "Monitor progress at:"
echo "  https://github.com/marcoparenzan/BlobBridge/actions"
echo ""
echo "Release will be available at:"
echo "  https://github.com/marcoparenzan/BlobBridge/releases/tag/${TAG}"
echo ""
