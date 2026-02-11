# GitHub Actions Workflows

This directory contains GitHub Actions workflows for BlobBridge.

## Workflows

### 1. Build and Release (`build-and-release.yml`)

**Purpose:** Automatically build and create GitHub releases with pre-compiled binaries.

**Triggers:**
- **Automatic**: When a version tag is pushed (e.g., `v1.0.0`, `v1.2.3`)
- **Manual**: Via workflow dispatch in GitHub UI

**What it does:**
1. ✅ Builds the project for multiple platforms
2. 📦 Creates ZIP archives for each platform:
   - Windows x64
   - Linux x64
   - macOS Intel (x64)
   - macOS Apple Silicon (ARM64)
3. 📝 Generates release notes
4. 🚀 Creates a GitHub Release with downloadable binaries

**How to create a release:**

```bash
# 1. Ensure your code is committed
git add .
git commit -m "Prepare release v1.0.0"

# 2. Create and push a version tag
git tag v1.0.0
git push origin v1.0.0

# The workflow will automatically trigger and create the release
```

**Manual trigger:**
1. Go to **Actions** tab in GitHub
2. Select **Build and Release** workflow
3. Click **Run workflow**
4. Choose branch and run

**Release notes:**
- If `CHANGELOG.md` exists in the root, it will be used
- Otherwise, a default release notes template is generated

---

### 2. CI Build (`ci.yml`)

**Purpose:** Continuous integration - verify builds on every push.

**Triggers:**
- Push to `main` or `develop` branches
- Pull requests to `main` or `develop`
- Manual trigger

**What it does:**
1. ✅ Builds on multiple platforms (Ubuntu, Windows, macOS)
2. 🧪 Runs tests (if available)
3. 🎨 Checks code formatting
4. 📦 Uploads build artifacts (7-day retention)

**Platforms tested:**
- Ubuntu (Linux x64)
- Windows (Windows x64)
- macOS (macOS x64)

---

## Version Tagging Convention

Use semantic versioning for tags:

- **Major version** (breaking changes): `v2.0.0`
- **Minor version** (new features): `v1.1.0`
- **Patch version** (bug fixes): `v1.0.1`
- **Pre-release**: `v1.0.0-alpha.1`, `v1.0.0-beta.1`, `v1.0.0-rc.1`

**Examples:**

```bash
# Regular releases
git tag v1.0.0
git tag v1.1.0
git tag v1.0.1

# Pre-releases (marked as "pre-release" in GitHub)
git tag v1.0.0-alpha.1
git tag v1.0.0-beta.1
git tag v1.0.0-rc.1

# Push tag to trigger workflow
git push origin v1.0.0
```

---

## Environment Requirements

### .NET Version
Both workflows use `.NET 10.0.x` (as configured in `env.DOTNET_VERSION`).

To change the .NET version, update the `DOTNET_VERSION` environment variable in the workflow files:

```yaml
env:
  DOTNET_VERSION: '10.0.x'  # Change this to your desired version
```

### Project Path
The workflows expect the project at:
```
src/BlobBridge/BlobBridge.csproj
```

If your project is located elsewhere, update the `PROJECT_PATH` variable:

```yaml
env:
  PROJECT_PATH: 'YourPath/YourProject.csproj'
```

---

## Artifacts

### Release Artifacts (build-and-release.yml)
- **Retention**: Permanent (attached to GitHub Release)
- **Files**: 
  - `blobbridge-win-x64.zip`
  - `blobbridge-linux-x64.zip`
  - `blobbridge-osx-x64.zip`
  - `blobbridge-osx-arm64.zip`

### Build Artifacts (ci.yml)
- **Retention**: 7 days
- **Files**: Platform-specific build outputs
- **Naming**: `blobbridge-{platform}-build-{run_number}`

---

## Customization

### Add More Platforms

To add additional platform builds, edit `build-and-release.yml`:

```yaml
- name: Publish - Windows ARM64
  run: dotnet publish ${{ env.PROJECT_PATH }} -c ${{ env.CONFIGURATION }} -r win-arm64 --self-contained -o ./publish/win-arm64

- name: Create ZIP for Windows ARM64
  run: |
    cd publish
    zip -r ../blobbridge-win-arm64.zip win-arm64/
    cd ..
```

Then add the file to the release:

```yaml
files: |
  blobbridge-win-x64.zip
  blobbridge-linux-x64.zip
  blobbridge-osx-x64.zip
  blobbridge-osx-arm64.zip
  blobbridge-win-arm64.zip  # New platform
```

### Custom Release Notes

Create a `CHANGELOG.md` file in the repository root with your release notes:

```markdown
# Changelog

## [1.0.0] - 2024-01-15

### Added
- Custom parameters support (YAML + CLI)
- Multi-platform release binaries

### Fixed
- Markup escaping in error messages

### Changed
- Improved template rendering
```

The workflow will automatically use this file for release notes.

---

## Permissions

The workflows require the following GitHub permissions:

- **contents: write** - To create releases and upload assets
- **GITHUB_TOKEN** - Automatically provided by GitHub Actions

No additional secrets are required!

---

## Troubleshooting

### Workflow doesn't trigger on tag push

**Solution:** Ensure you're pushing the tag itself:
```bash
git push origin v1.0.0  # ✅ Correct
git push                 # ❌ Won't trigger
```

### Build fails with "SDK not found"

**Solution:** Update the `DOTNET_VERSION` in the workflow to match your project's target framework.

### ZIP command not found (Windows)

**Solution:** The workflow runs on Ubuntu, which has `zip` pre-installed. If you need to run on Windows, use PowerShell compression:

```yaml
- name: Create ZIP (Windows)
  shell: pwsh
  run: Compress-Archive -Path ./publish/win-x64/* -DestinationPath blobbridge-win-x64.zip
```

---

## Status Badges

Add build status badges to your README:

```markdown
[![Build and Release](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml)

[![CI Build](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml)
```

---

## Quick Reference

| Task | Command |
|------|---------|
| Create release | `git tag v1.0.0 && git push origin v1.0.0` |
| Delete tag locally | `git tag -d v1.0.0` |
| Delete tag remotely | `git push origin :refs/tags/v1.0.0` |
| List all tags | `git tag -l` |
| View workflow runs | Go to **Actions** tab in GitHub |
| Download artifacts | Go to workflow run → **Artifacts** section |

---

## Example Workflow

Complete example of releasing version 1.0.0:

```bash
# 1. Commit your changes
git add .
git commit -m "Release v1.0.0 - Custom parameters feature"

# 2. Create tag
git tag v1.0.0 -a -m "Version 1.0.0

- Added custom parameters (YAML + CLI)
- Fixed markup escaping bug
- Improved documentation"

# 3. Push code and tag
git push origin main
git push origin v1.0.0

# 4. Watch the workflow in GitHub Actions
# https://github.com/marcoparenzan/BlobBridge/actions

# 5. Release will be created automatically at:
# https://github.com/marcoparenzan/BlobBridge/releases
```

---

For more information about GitHub Actions, see the [official documentation](https://docs.github.com/en/actions).
