# GitHub Actions Setup - Summary

## ✅ Files Created

### Workflows
- ✅ `.github/workflows/build-and-release.yml` - Automatic release creation on tags
- ✅ `.github/workflows/ci.yml` - Continuous integration on push/PR
- ✅ `.github/workflows/README.md` - Complete workflow documentation

### Helper Scripts
- ✅ `create-release.sh` - Bash script to create releases (Linux/macOS)
- ✅ `create-release.ps1` - PowerShell script to create releases (Windows)

### Documentation
- ✅ `CHANGELOG.md` - Updated with latest features

## 🚀 How to Create a Release

### Quick Method (Recommended)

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

### Manual Method

```bash
# 1. Commit your changes
git add .
git commit -m "Prepare release v1.0.0"

# 2. Create and push tag
git tag v1.0.0 -a -m "Release v1.0.0"
git push origin main
git push origin v1.0.0
```

## 📦 What Happens When You Create a Release

1. **Workflow Triggers** - `build-and-release.yml` starts automatically
2. **Multi-Platform Builds**:
   - Windows x64
   - Linux x64
   - macOS Intel (x64)
   - macOS Apple Silicon (ARM64)
3. **ZIP Archives Created** - Self-contained binaries for each platform
4. **GitHub Release** - Automatically created with:
   - Release notes from CHANGELOG.md
   - Downloadable ZIP files
   - Proper versioning (pre-release detection)

## 📊 Workflow Status

After pushing a tag, monitor the build at:
```
https://github.com/marcoparenzan/BlobBridge/actions
```

Release will appear at:
```
https://github.com/marcoparenzan/BlobBridge/releases
```

## 🔄 Continuous Integration

The CI workflow runs automatically on:
- Every push to `main` or `develop`
- Every pull request
- Manual trigger from GitHub UI

**What it does:**
- ✅ Builds on Ubuntu, Windows, macOS
- ✅ Runs tests
- ✅ Checks code formatting
- ✅ Uploads artifacts (7-day retention)

## 📝 Version Naming Convention

Use semantic versioning:

- **Major** (breaking changes): `v2.0.0`
- **Minor** (new features): `v1.1.0`
- **Patch** (bug fixes): `v1.0.1`
- **Pre-release**: `v1.0.0-alpha.1`, `v1.0.0-beta.1`, `v1.0.0-rc.1`

Pre-releases are automatically marked as "Pre-release" in GitHub.

## 🛠️ Configuration

### .NET Version
Currently set to: `.NET 10.0.x`

To change, update in both workflow files:
```yaml
env:
  DOTNET_VERSION: '10.0.x'
```

### Project Path
Currently: `src/BlobBridge/BlobBridge.csproj`

To change, update in both workflow files:
```yaml
env:
  PROJECT_PATH: 'your/path/YourProject.csproj'
```

## 💡 Tips

### 1. Test Before Release
```bash
# Run CI locally
dotnet build
dotnet test
dotnet publish -c Release -r win-x64
```

### 2. Update CHANGELOG
The helper scripts will automatically update `CHANGELOG.md` with:
- Release date
- Version number
- New "Unreleased" section for next changes

### 3. Delete a Tag (if needed)
```bash
# Local
git tag -d v1.0.0

# Remote
git push origin :refs/tags/v1.0.0
```

### 4. Manual Workflow Trigger
Go to GitHub → Actions → Select workflow → Run workflow

## 📚 Documentation

For complete details, see:
- `.github/workflows/README.md` - Full workflow documentation
- `CHANGELOG.md` - Release history

## 🎯 Next Steps

1. **Test the setup** - Create a test release (e.g., `v0.1.0-test`)
   ```bash
   ./create-release.sh 0.1.0-test "Test release"
   ```

2. **Watch the workflow** - Monitor in GitHub Actions

3. **Verify the release** - Check that ZIP files are created

4. **Create real release** - When ready, create v1.0.0
   ```bash
   ./create-release.sh 1.0.0 "First stable release"
   ```

## ⚠️ Important Notes

- Tags are **immutable** - once pushed, avoid changing them
- Releases are **permanent** - plan your versioning carefully  
- The workflow requires **GITHUB_TOKEN** (automatically provided)
- No additional secrets or permissions needed!

## 🎉 Ready to Release!

Everything is set up. Just run:

```bash
./create-release.sh 1.0.0
```

And watch your release be built and published automatically! 🚀
