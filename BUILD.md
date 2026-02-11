# Building BlobBridge .NET 10 Executable

This document describes how to build self-contained executables for BlobBridge targeting .NET 10.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later

## Quick Start

### Using Build Scripts

#### Linux/macOS
```bash
# Build for all platforms (linux-x64, win-x64, osx-x64, osx-arm64)
./build.sh

# Build for specific platforms only
./build.sh linux-x64 win-x64
```

#### Windows
```powershell
# Build for all platforms (linux-x64, win-x64, osx-x64, osx-arm64)
.\build.ps1

# Build for specific platforms only
.\build.ps1 -Platforms @("win-x64", "linux-x64")
```

### Manual Build

#### Build for Current Platform (Framework-Dependent)
```bash
cd src
dotnet build BlobBridge.slnx
```

The output will be in `src/BlobBridge/bin/Debug/net10.0/`.

#### Build Self-Contained Executable for Specific Platform
```bash
cd src/BlobBridge
dotnet publish -c Release -r <RUNTIME_IDENTIFIER> --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false
```

Replace `<RUNTIME_IDENTIFIER>` with one of:
- `linux-x64` - Linux 64-bit
- `win-x64` - Windows 64-bit
- `osx-x64` - macOS Intel 64-bit
- `osx-arm64` - macOS Apple Silicon (ARM64)

The output will be in `src/BlobBridge/bin/Release/net10.0/<RUNTIME_IDENTIFIER>/publish/`.

## Output

Build scripts create executables in the `publish/` directory:
- `publish/linux-x64/BlobBridge` - Linux executable (~91 MB)
- `publish/win-x64/BlobBridge.exe` - Windows executable (~92 MB)
- `publish/osx-x64/BlobBridge` - macOS Intel executable (~90 MB)
- `publish/osx-arm64/BlobBridge` - macOS Apple Silicon executable (~97 MB)

## Platform-Specific Notes

### Linux
The executable requires:
- glibc 2.17 or later (most modern distributions)
- libicu (usually pre-installed)

### Windows
- The executable is standalone and requires no additional dependencies
- Runs on Windows 10 1607+ or Windows Server 2016+
- An additional `Microsoft.Data.SqlClient.SNI.dll` file is included for SQL Server connectivity

### macOS
- Intel Macs: Use `osx-x64`
- Apple Silicon (M1/M2/M3): Use `osx-arm64`
- Requires macOS 10.15 (Catalina) or later

## Testing the Executable

```bash
# Linux/macOS
./publish/linux-x64/BlobBridge --help
./publish/linux-x64/BlobBridge --version

# Windows
.\publish\win-x64\BlobBridge.exe --help
.\publish\win-x64\BlobBridge.exe --version
```

## Troubleshooting

### Build Warnings
The build may show some nullable reference warnings. These are informational and do not affect functionality.

### Large Executable Size
Self-contained executables include the .NET runtime and all dependencies, resulting in larger file sizes (~90-97 MB). This is expected and allows the executable to run without requiring .NET to be installed on the target machine.

To create a smaller executable that requires .NET 10 runtime to be installed:
```bash
dotnet publish -c Release -r <RUNTIME_IDENTIFIER> --self-contained false
```

## CI/CD Integration

For automated builds in CI/CD pipelines:

```yaml
# GitHub Actions example
- name: Setup .NET
  uses: actions/setup-dotnet@v3
  with:
    dotnet-version: '10.0.x'

- name: Build executables
  run: ./build.sh
```

## Additional Resources

- [.NET 10 Documentation](https://docs.microsoft.com/dotnet/core/)
- [Runtime Identifiers](https://docs.microsoft.com/dotnet/core/rid-catalog)
- [Self-Contained Deployment](https://docs.microsoft.com/dotnet/core/deploying/deploy-with-cli#publish-self-contained)
