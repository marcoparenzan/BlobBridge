# Release Guide for BlobBridge v1.0.0

## Release Information

**Version:** 1.0.0  
**Release Date:** 2026-02-11  
**Type:** Initial Official Release

## What's Included in v1.0.0

This is the first official release of BlobBridge, including all features developed to date:

### Major Features
- **Custom Parameters Feature**: Dynamic configuration with YAML defaults and CLI overrides
- **GitHub Actions Workflows**: Automated CI/CD with multi-platform builds
- **Multiple Data Sources**: SQL Server and PostgreSQL support
- **Multiple Destinations**: 
  - Azure Blob Storage
  - Azure Data Lake Gen2
  - Azure Event Hubs
  - Azure Service Bus
  - RabbitMQ
- **Multiple Output Formats**: Parquet, JSON, YAML
- **Flexible Authentication**: ConnectionString, Service Principal, Managed Identity, SAS Token
- **Template Engine**: Scriban templates for dynamic queries and paths
- **Identity-Based Authentication Pattern**: Centralized credential management

### Bug Fixes
- Fixed Spectre.Console markup escaping errors
- Corrected Event Hub documentation

### Documentation
- Comprehensive guides for all features
- Quick reference guides
- Example configurations
- Implementation details

## How to Create the Release

The repository is now prepared for release v1.0.0. Follow these steps to complete the release:

### Option 1: Using the Release Script (Linux/macOS)

```bash
# Navigate to repository root
cd /path/to/BlobBridge

# Run the release script
./create-release.sh 1.0.0 "Initial release with comprehensive features"
```

### Option 2: Using the Release Script (Windows)

```powershell
# Navigate to repository root
cd C:\path\to\BlobBridge

# Run the release script
.\create-release.ps1 1.0.0 "Initial release with comprehensive features"
```

### Option 3: Manual Release Process

If you prefer to create the release manually:

```bash
# Ensure you're on the main branch
git checkout main

# Merge the release preparation
git merge copilot/create-release-version

# Create an annotated tag
git tag -a v1.0.0 -m "Release v1.0.0 - Initial release with comprehensive features"

# Push the changes and tag
git push origin main
git push origin v1.0.0
```

## What Happens After Tagging

Once the `v1.0.0` tag is pushed to GitHub, the following will occur automatically:

1. **GitHub Actions Workflow** (`build-and-release.yml`) will be triggered
2. **Multi-Platform Builds** will be created:
   - Windows (x64)
   - Linux (x64)
   - macOS (x64, ARM64)
3. **ZIP Archives** will be created for each platform
4. **GitHub Release** will be automatically created at:
   - https://github.com/marcoparenzan/BlobBridge/releases/tag/v1.0.0
5. **Binaries** will be attached to the release as downloadable assets

## Monitoring the Release

After pushing the tag, monitor the build process at:
- https://github.com/marcoparenzan/BlobBridge/actions

The workflow typically takes 5-10 minutes to complete.

## Release Checklist

- [x] CHANGELOG.md updated with v1.0.0 and release date
- [x] Version set in BlobBridge.csproj (1.0.0)
- [x] Project builds successfully in Release mode
- [x] Version verified in built assembly
- [ ] Tag created and pushed to GitHub
- [ ] GitHub Actions workflow completes successfully
- [ ] Release appears on GitHub Releases page
- [ ] Binaries are downloadable from release

## Post-Release Tasks

After the release is published:

1. **Verify Downloads**: Test downloading and running binaries from each platform
2. **Update Documentation**: Ensure README badges are up-to-date
3. **Announce Release**: Consider announcing the release to users/community
4. **Monitor Issues**: Watch for any issues reported with the release

## Rollback Procedure

If issues are found after release:

1. Delete the tag from GitHub:
   ```bash
   git push origin :refs/tags/v1.0.0
   git tag -d v1.0.0
   ```

2. Fix the issues in the code

3. Re-run the release process with a patch version (1.0.1)

## Support

For questions or issues with the release process:
- Check the release scripts: `create-release.sh` or `create-release.ps1`
- Review GitHub Actions workflows in `.github/workflows/`
- Consult `GITHUB-ACTIONS-SETUP.md` for workflow documentation

---

**Note**: This release preparation was created by GitHub Copilot. The actual tag creation and GitHub Release publication requires executing the release script or manually creating the tag as described above.
