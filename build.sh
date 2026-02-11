#!/bin/bash
# Build script for BlobBridge .NET 10 executable
# This script builds self-contained executables for multiple platforms

set -e  # Exit on error

# Colors for output
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

print_info() {
    echo -e "${GREEN}[INFO]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

# Navigate to project directory
SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
PROJECT_DIR="$SCRIPT_DIR/src/BlobBridge"

cd "$PROJECT_DIR"

# Configuration
CONFIGURATION="Release"
OUTPUT_DIR="$SCRIPT_DIR/publish"

# Parse command line arguments
PLATFORMS=("linux-x64" "win-x64" "osx-x64" "osx-arm64")
if [ "$#" -gt 0 ]; then
    PLATFORMS=("$@")
fi

print_info "Building BlobBridge for .NET 10"
print_info "Configuration: $CONFIGURATION"
print_info "Platforms: ${PLATFORMS[*]}"
echo ""

# Clean previous publish output
if [ -d "$OUTPUT_DIR" ]; then
    print_info "Cleaning previous publish output..."
    rm -rf "$OUTPUT_DIR"
fi

# Create output directory
mkdir -p "$OUTPUT_DIR"

# Build for each platform
for PLATFORM in "${PLATFORMS[@]}"; do
    print_info "Building for $PLATFORM..."
    
    dotnet publish \
        -c "$CONFIGURATION" \
        -r "$PLATFORM" \
        --self-contained true \
        -p:PublishSingleFile=true \
        -p:PublishTrimmed=false \
        -o "$OUTPUT_DIR/$PLATFORM"
    
    # Remove unnecessary files
    rm -f "$OUTPUT_DIR/$PLATFORM"/*.pdb
    
    # Show file size
    if [ "$PLATFORM" = "win-x64" ]; then
        SIZE=$(ls -lh "$OUTPUT_DIR/$PLATFORM/BlobBridge.exe" | awk '{print $5}')
        print_info "Built $PLATFORM: BlobBridge.exe ($SIZE)"
    else
        SIZE=$(ls -lh "$OUTPUT_DIR/$PLATFORM/BlobBridge" | awk '{print $5}')
        print_info "Built $PLATFORM: BlobBridge ($SIZE)"
    fi
    
    echo ""
done

print_info "Build completed successfully!"
print_info "Output directory: $OUTPUT_DIR"
echo ""
echo "To run the executable:"
echo "  Linux/macOS: $OUTPUT_DIR/<platform>/BlobBridge"
echo "  Windows:     $OUTPUT_DIR/win-x64/BlobBridge.exe"
