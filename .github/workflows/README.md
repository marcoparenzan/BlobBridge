# GitHub Actions Workflows

This directory contains automated workflows for BlobBridge continuous integration and release management.

## Workflows

### 1. Build and Release (`build-and-release.yml`)

**Trigger:** When a version tag is pushed (e.g., `v1.0.0`)

**Purpose:** Automatically builds multi-platform binaries and creates a GitHub release.

**Platforms:**
- Windows x64
- Linux x64
- macOS Intel (x64)
- macOS Apple Silicon (ARM64)

**Steps:**
1. Builds self-contained binaries for each platform
2. Creates ZIP archives
3. Uploads artifacts
4. Creates a GitHub release with all binaries attached

**Usage:**
```bash
# Create and push a release tag
git tag v1.0.0 -a -m "Release v1.0.0"
git push origin v1.0.0

# Or use the helper script
./create-release.sh 1.0.0
```

### 2. CI Build (`ci.yml`)

**Trigger:** 
- Push to `main`, `develop`, or `feature/**` branches
- Pull requests to `main` or `develop`
- Manual workflow dispatch

**Purpose:** Validates code builds correctly on all platforms.

**Platforms:**
- Ubuntu (Linux)
- Windows
- macOS

**Steps:**
1. Restores dependencies
2. Builds in Release configuration
3. Uploads build artifacts (7-day retention)

## Configuration

### .NET Version

Both workflows use .NET 10.0. To change the version:

```yaml
env:
  DOTNET_VERSION: '10.0.x'  # Update this line
```

### Project Path

The project path is configured in both workflows:

```yaml
env:
  PROJECT_PATH: 'src/BlobBridge/BlobBridge.csproj'
```

## Creating a Release

### Method 1: Using Helper Scripts (Recommended)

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
./create-release.sh 1.0.0 "Initial release with custom parameters"
```

### Method 2: Manual Process

```bash
# 1. Ensure all changes are committed
git add .
git commit -m "Prepare release v1.0.0"

# 2. Create annotated tag
git tag v1.0.0 -a -m "Release v1.0.0"

# 3. Push changes and tag
git push origin main
git push origin v1.0.0
```

## Versioning

Follow [Semantic Versioning](https://semver.org/):

- **MAJOR.MINOR.PATCH** - e.g., `1.2.3`
  - MAJOR: Breaking changes
  - MINOR: New features (backward compatible)
  - PATCH: Bug fixes

- **Pre-releases** - e.g., `1.0.0-alpha.1`, `1.0.0-beta.1`, `1.0.0-rc.1`
  - Automatically marked as "Pre-release" in GitHub
  - Useful for testing before stable release

## Monitoring

### Workflow Runs

View workflow runs at:
```
https://github.com/marcoparenzan/BlobBridge/actions
```

### Releases

View releases at:
```
https://github.com/marcoparenzan/BlobBridge/releases
```

## Artifacts

### Build Artifacts (CI)
- Retained for 7 days
- Available for download from workflow runs
- Contains compiled binaries for each platform

### Release Artifacts
- Permanent (attached to GitHub releases)
- ZIP archives for each platform
- Self-contained executables (no .NET runtime required)

## Permissions

The workflows use `GITHUB_TOKEN` which is automatically provided by GitHub Actions.

**Required permissions for release creation:**
- `contents: write` - To create releases and upload assets

These permissions are already configured in the workflows.

## Troubleshooting

### Build Fails

1. Check the .NET SDK version matches your local development version
2. Ensure all dependencies are properly referenced in `.csproj`
3. Test locally with:
   ```bash
   dotnet build --configuration Release
   dotnet publish --runtime win-x64 --self-contained
   ```

### Release Not Created

1. Verify the tag format is correct: `v1.0.0` (must start with `v`)
2. Check workflow permissions in repository settings
3. Review workflow run logs for errors

### Artifacts Not Uploaded

1. Check artifact paths in workflow
2. Verify ZIP creation step completed successfully
3. Review artifact upload logs

## Manual Workflow Trigger

You can manually trigger the CI workflow:

1. Go to **Actions** tab in GitHub
2. Select **CI Build** workflow
3. Click **Run workflow**
4. Choose branch and click **Run workflow** button

## Deleting a Tag/Release

If you need to delete a tag:

```bash
# Delete local tag
git tag -d v1.0.0

# Delete remote tag
git push origin :refs/tags/v1.0.0
```

Then delete the release from GitHub UI:
1. Go to repository releases
2. Click on the release
3. Click **Delete** button

## Best Practices

1. **Test before releasing**
   - Run CI builds on feature branches
   - Verify builds succeed on all platforms
   - Test binaries locally if possible

2. **Update CHANGELOG**
   - Document changes before release
   - Use the helper scripts (they update CHANGELOG automatically)

3. **Use semantic versioning**
   - Follow MAJOR.MINOR.PATCH format
   - Use pre-release tags for testing

4. **Don't modify tags**
   - Tags should be immutable
   - If you need to fix something, create a new version

## Example Release Flow

```bash
# 1. Finish feature development
git checkout develop
git add .
git commit -m "Add new feature"

# 2. Merge to main
git checkout main
git merge develop

# 3. Update CHANGELOG (done automatically by script)

# 4. Create release
./create-release.sh 1.0.0 "First stable release"

# 5. Monitor workflow
# Visit: https://github.com/marcoparenzan/BlobBridge/actions

# 6. Verify release
# Visit: https://github.com/marcoparenzan/BlobBridge/releases
```

## Support

For issues with workflows:
1. Check workflow run logs in Actions tab
2. Verify .NET version compatibility
3. Test build locally first
4. Open an issue with workflow logs attached
