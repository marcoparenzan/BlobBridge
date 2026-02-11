# Build script for BlobBridge .NET 10 executable
# This script builds self-contained executables for multiple platforms

param(
    [string[]]$Platforms = @("linux-x64", "win-x64", "osx-x64", "osx-arm64")
)

$ErrorActionPreference = "Stop"

# Navigate to project directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectDir = Join-Path $ScriptDir "src\BlobBridge"

Set-Location $ProjectDir

# Configuration
$Configuration = "Release"
$OutputDir = Join-Path $ScriptDir "publish"

Write-Host "[INFO] Building BlobBridge for .NET 10" -ForegroundColor Green
Write-Host "[INFO] Configuration: $Configuration" -ForegroundColor Green
Write-Host "[INFO] Platforms: $($Platforms -join ', ')" -ForegroundColor Green
Write-Host ""

# Clean previous publish output
if (Test-Path $OutputDir) {
    Write-Host "[INFO] Cleaning previous publish output..." -ForegroundColor Green
    Remove-Item -Recurse -Force $OutputDir
}

# Create output directory
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null

# Build for each platform
foreach ($Platform in $Platforms) {
    Write-Host "[INFO] Building for $Platform..." -ForegroundColor Green
    
    dotnet publish `
        -c $Configuration `
        -r $Platform `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:PublishTrimmed=false `
        -o (Join-Path $OutputDir $Platform)
    
    # Remove unnecessary files
    Get-ChildItem -Path (Join-Path $OutputDir $Platform) -Filter "*.pdb" | Remove-Item -Force
    
    # Show file size
    if ($Platform -eq "win-x64") {
        $ExePath = Join-Path $OutputDir "$Platform\BlobBridge.exe"
        $Size = (Get-Item $ExePath).Length / 1MB
        Write-Host "[INFO] Built $Platform`: BlobBridge.exe ($([Math]::Round($Size, 2)) MB)" -ForegroundColor Green
    } else {
        $ExePath = Join-Path $OutputDir "$Platform\BlobBridge"
        $Size = (Get-Item $ExePath).Length / 1MB
        Write-Host "[INFO] Built $Platform`: BlobBridge ($([Math]::Round($Size, 2)) MB)" -ForegroundColor Green
    }
    
    Write-Host ""
}

Write-Host "[INFO] Build completed successfully!" -ForegroundColor Green
Write-Host "[INFO] Output directory: $OutputDir" -ForegroundColor Green
Write-Host ""
Write-Host "To run the executable:"
Write-Host "  Linux/macOS: $OutputDir/<platform>/BlobBridge"
Write-Host "  Windows:     $OutputDir\win-x64\BlobBridge.exe"
