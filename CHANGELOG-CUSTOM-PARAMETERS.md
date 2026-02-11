# Changelog - Custom Parameters Feature

## Version 1.1.0 - Custom Parameters Support

### 🎉 New Features

#### Dual Parameter Support (YAML + Command Line)
- **YAML Parameters**: Define default parameters in the configuration file
- **CLI Parameters**: Override parameters from command line with `--param key=value`
- **Priority System**: Command line parameters override YAML parameters

### 📝 Changes

#### Configuration Model
- Added `parameters` section to YAML configuration schema
- Parameters defined as key-value dictionary in YAML

#### Command Line Interface
- New option: `--param` (short form: `-p`)
- Format: `--param key=value`
- Can be specified multiple times
- Displays parameter source (YAML or CLI) in console output

#### Template System
- All parameters accessible via `{{ parameters.keyName }}` in templates
- Works in queries, outputNames, tableNames, custom properties

### 💡 Usage

**Define defaults in YAML:**
```yaml
parameters:
  environment: "dev"
  region: "us-east-1"
```

**Override from CLI:**
```bash
blobbridge config.yaml --param environment=production
```

**Result:**
- `environment`: "production" (from CLI)
- `region`: "us-east-1" (from YAML)

### 📚 Documentation

New documentation files:
- `CUSTOM-PARAMETERS.md` - Complete guide
- `CUSTOM-PARAMETERS-QUICKREF.md` - Quick reference
- `CUSTOM-PARAMETERS-IMPLEMENTATION.md` - Technical details
- `config-yaml-cli-params.yaml` - Complete example
- `config-with-parameters-example.yaml` - Basic example
- `run-with-parameters.sh` - Shell script example
- `run-with-parameters.bat` - Batch script example

Updated documentation:
- `README.md` - Added custom parameters section
- `AZURE-EVENT-HUB.md` - Fixed documentation to reflect actual behavior

### 🔄 Backward Compatibility

✅ **100% backward compatible**
- Existing configurations work without changes
- `parameters` section in YAML is optional
- CLI `--param` option is optional
- If no parameters defined, empty dictionary is used

### 🎯 Use Cases

1. **Multi-Environment**: Same config file for dev/staging/prod
2. **CI/CD Integration**: Pass dynamic values from pipeline
3. **Date Partitioning**: Runtime date-based filtering
4. **Regional Deployments**: Region-specific overrides
5. **Security**: Keep secrets out of YAML, pass via CLI

### 🧪 Testing

- ✅ Build successful
- ✅ All handlers updated
- ✅ No breaking changes
- ✅ Backward compatible

### 🔧 Technical Details

**Modified Files:**
- `BlobBridge/Models/ExportConfiguration.cs`
- `BlobBridge/Models/TemplateContext.cs`
- `BlobBridge/Commands/SqlCommand.cs`
- `BlobBridge/Services/Utilities/TemplateRenderer.cs`
- `BlobBridge/Services/Exports/SqlExportService.cs`
- `BlobBridge/Services/Destinations/IDestinationHandler.cs`
- `BlobBridge/Services/Destinations/DestinationHandlerBase.cs`
- All destination handlers (EventHub, Blob, DataLake, ServiceBus, RabbitMQ)

**New Files:**
- Documentation and examples (see above)

### 📋 Migration Guide

**Before (CLI-only):**
```bash
blobbridge config.yaml \
  --param env=dev \
  --param region=us-east-1 \
  --param year=2024
```

**After (Hybrid - recommended):**

**config.yaml:**
```yaml
parameters:
  env: "dev"
  region: "us-east-1"
  year: "2024"
```

**Development:**
```bash
blobbridge config.yaml
```

**Production:**
```bash
blobbridge config.yaml --param env=production
```

### 🚀 Getting Started

1. Add `parameters` section to your YAML config
2. Define default values
3. Override from CLI when needed
4. Parameters available in all templates via `{{ parameters.keyName }}`

### 📖 Learn More

- [CUSTOM-PARAMETERS.md](CUSTOM-PARAMETERS.md) - Full documentation
- [CUSTOM-PARAMETERS-QUICKREF.md](CUSTOM-PARAMETERS-QUICKREF.md) - Quick reference
- [config-yaml-cli-params.yaml](config-yaml-cli-params.yaml) - Working example

---

**Release Date:** 2024-01-15  
**Version:** 1.1.0  
**Compatibility:** .NET 10
