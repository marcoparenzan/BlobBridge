# GitHub Actions Workflows

This directory contains the automated workflows for BlobBridge.

## Workflows

### 1. CI Build (`ci.yml`)

**Trigger:** Every push to `main` or `develop` branches, and on pull requests

**Purpose:** Continuous Integration - ensures the code builds successfully on all platforms

**Platforms:**
- Ubuntu (Linux)
- Windows
- macOS

**Steps:**
1. Checkout code
2. Setup .NET 10.0
3. Restore dependencies
4. Build in Release configuration
5. Run tests (if available)
6. Upload build artifacts (Ubuntu only)

**Artifacts:** Build artifacts are retained for 7 days

### 2. Build and Release (`build-and-release.yml`)

**Trigger:** When a git tag matching `v*.*.*` is pushed (e.g., `v1.0.0`)

**Purpose:** Automatically build, publish, and create a GitHub release with binaries

**Platforms built:**
- Windows x64
- Linux x64
- macOS x64 (Intel)
- macOS ARM64 (Apple Silicon)

**Steps:**
1. Checkout code
2. Setup .NET 10.0
3. Extract version from tag
4. Restore dependencies
5. Publish self-contained binaries for each platform
6. Create ZIP archives for each platform
7. Extract release notes from CHANGELOG.md
8. Determine if it's a pre-release (based on version)
9. Create GitHub Release with all ZIP files
10. Upload artifacts

**Release Artifacts:**
- `BlobBridge-{version}-win-x64.zip` - Windows 64-bit
- `BlobBridge-{version}-linux-x64.zip` - Linux 64-bit
- `BlobBridge-{version}-osx-x64.zip` - macOS Intel
- `BlobBridge-{version}-osx-arm64.zip` - macOS Apple Silicon

**Features:**
- Self-contained binaries (no .NET runtime required)
- Single-file executables
- Version number embedded in binaries
- Automatic pre-release detection (alpha, beta, rc, preview)
- Release notes from CHANGELOG.md

## Creating a Release

### Using the Helper Script (Recommended)

**Linux/macOS:**
```bash
./create-release.sh 1.0.0
```

**Windows (PowerShell):**
```powershell
.\create-release.ps1 1.0.0
```

**With custom message:**
```bash
./create-release.sh 1.0.0 "Initial release with all features"
```

### Manual Method

```bash
# 1. Ensure your working directory is clean
git status

# 2. Commit any changes
git add .
git commit -m "Prepare release v1.0.0"

# 3. Create an annotated tag
git tag -a v1.0.0 -m "Release v1.0.0"

# 4. Push the tag (this triggers the workflow)
git push origin main
git push origin v1.0.0
```

## Version Naming Convention

Use [Semantic Versioning](https://semver.org/):

- **Major version** (breaking changes): `v2.0.0`
- **Minor version** (new features): `v1.1.0`
- **Patch version** (bug fixes): `v1.0.1`
- **Pre-releases**: `v1.0.0-alpha.1`, `v1.0.0-beta.1`, `v1.0.0-rc.1`

Examples:
- `v1.0.0` - First stable release
- `v1.1.0` - Added new features
- `v1.1.1` - Bug fixes
- `v2.0.0-beta.1` - Beta version of 2.0.0

Pre-release versions are automatically marked as "Pre-release" in GitHub.

## Monitoring Workflows

### View Workflow Runs
Go to: https://github.com/marcoparenzan/BlobBridge/actions

### View Releases
Go to: https://github.com/marcoparenzan/BlobBridge/releases

### Workflow Status Badges

Add these to your README.md:

```markdown
[![Build and Release](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml)
[![CI Build](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml)
```

## Configuration

### Changing .NET Version

Update both workflow files:

```yaml
env:
  DOTNET_VERSION: '10.0.x'  # Change to your version
```

### Changing Project Path

Update both workflow files:

```yaml
env:
  PROJECT_PATH: 'src/BlobBridge/BlobBridge.csproj'  # Change to your path
```

### Adding More Platforms

To add a new platform, add a new publish step in `build-and-release.yml`:

```yaml
- name: Build {Platform} {Architecture}
  run: |
    dotnet publish ${{ env.PROJECT_PATH }} \
      -c Release \
      -r {runtime-identifier} \
      --self-contained true \
      -p:PublishSingleFile=true \
      -p:Version=${{ steps.version.outputs.version }} \
      -o publish/{runtime-identifier}
```

Common runtime identifiers:
- `win-x64` - Windows 64-bit
- `win-x86` - Windows 32-bit
- `win-arm64` - Windows ARM64
- `linux-x64` - Linux 64-bit
- `linux-arm64` - Linux ARM64
- `osx-x64` - macOS Intel
- `osx-arm64` - macOS Apple Silicon

## Troubleshooting

### Workflow doesn't trigger on tag push

Check:
1. Tag format matches `v*.*.*` (e.g., `v1.0.0`)
2. Tag was pushed to GitHub: `git push origin v1.0.0`
3. Repository has Actions enabled

### Build fails

Check:
1. .NET version is correct in workflow
2. Project path is correct
3. All dependencies restore successfully
4. Code compiles locally: `dotnet build -c Release`

### Release creation fails

Check:
1. Workflow has `contents: write` permission
2. GITHUB_TOKEN is available (automatically provided)
3. Tag doesn't already exist
4. ZIP files were created successfully

### Testing locally

Before creating a release, test the publish step locally:

```bash
# Test Windows build
dotnet publish src/BlobBridge/BlobBridge.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o test-publish/win-x64

# Test Linux build
dotnet publish src/BlobBridge/BlobBridge.csproj \
  -c Release \
  -r linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o test-publish/linux-x64
```

## Manual Workflow Dispatch

You can also trigger the release workflow manually from the GitHub UI:

1. Go to Actions → Build and Release
2. Click "Run workflow"
3. Enter the version number (without 'v' prefix)
4. Click "Run workflow"

This is useful for:
- Testing the workflow
- Creating releases without tags
- Re-running failed releases

## Security

- GITHUB_TOKEN is automatically provided by GitHub Actions
- No additional secrets are required
- Workflows run in isolated environments
- Artifacts are stored securely by GitHub

## Best Practices

1. **Update CHANGELOG.md** before creating a release
2. **Test locally** before pushing a tag
3. **Use semantic versioning** for clarity
4. **Review workflow runs** after pushing tags
5. **Keep workflow files updated** with project changes
6. **Use pre-releases** for testing major changes
7. **Don't delete tags** once pushed (they're permanent)

## Additional Resources

- [GitHub Actions Documentation](https://docs.github.com/en/actions)
- [.NET CLI Documentation](https://learn.microsoft.com/en-us/dotnet/core/tools/)
- [Semantic Versioning](https://semver.org/)
- [Repository Releases](https://github.com/marcoparenzan/BlobBridge/releases)
