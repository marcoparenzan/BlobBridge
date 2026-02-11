# Custom Parameters Feature - Implementation Summary

## Overview

Added support for custom parameters that can be defined in the YAML configuration file and/or passed from the command line. Parameters can be used throughout the configuration in templates (queries, output names, table names, etc.). **Command line parameters override YAML parameters**, allowing for flexible configuration management.

## Changes Made

### 1. Configuration Model (`BlobBridge/Models/ExportConfiguration.cs`)
- Added `Parameters` property of type `Dictionary<string, string>?`
- Parameters defined in YAML configuration are loaded into this dictionary

### 2. Command Line Interface (`BlobBridge/Commands/SqlCommand.cs`)
- Added `--param` (or `-p`) option to accept custom parameters in `key=value` format
- Implemented **merge logic** with priority:
  1. First, load parameters from YAML configuration
  2. Then, override with command line parameters
- Added visual indicators in console output showing parameter source (YAML or CLI)
- Pass merged parameters to `SqlExportService.ExecuteAsync`

### 2. Template Context (`BlobBridge/Models/TemplateContext.cs`)
- Added `Parameters` property of type `Dictionary<string, string>`
- Parameters are now available in all Scriban templates via `{{ parameters.keyName }}`

### 3. Template Renderer (`BlobBridge/Services/Utilities/TemplateRenderer.cs`)
- Modified `Render` method to accept optional `customParameters` parameter
- Custom parameters are added to the template context

### 4. Export Service (`BlobBridge/Services/Exports/SqlExportService.cs`)
- Modified `ExecuteAsync` method signature to accept `customParameters`
- Pass parameters to `TemplateRenderer.Render` for:
  - Output name rendering
  - Table name rendering
  - Query rendering
- Forward parameters to destination handlers

### 5. Destination Handler Interface (`BlobBridge/Services/Destinations/IDestinationHandler.cs`)
- Updated `ExportAsync` method signature to include `Dictionary<string, string>? customParameters`

### 6. Destination Handler Base (`BlobBridge/Services/Destinations/DestinationHandlerBase.cs`)
- Added `CustomParameters` protected property
- Added `SetCustomParameters` helper method
- Modified `RenderTemplate` to use `CustomParameters` when calling `TemplateRenderer.Render`
- Updated `ExportAsync` abstract method signature

### 7. All Destination Handlers
Updated to implement new interface:
- `EventHubHandler.cs` - Call `SetCustomParameters` at start of `ExportAsync`
- `BlobStorageHandler.cs` - Call `SetCustomParameters` at start of `ExportAsync`
- `DataLakeHandler.cs` - Call `SetCustomParameters` at start of `ExportAsync`
- `ServiceBusHandler.cs` - Call `SetCustomParameters` at start of `ExportAsync`
- `RabbitMQHandler.cs` - Call `SetCustomParameters` at start of `ExportAsync`

### 8. Documentation
- Created `CUSTOM-PARAMETERS.md` - Comprehensive guide with:
  - YAML and CLI parameter definition
  - Parameter priority/override rules
  - Usage instructions
  - Template examples
  - Use cases (multi-environment, date partitioning, CI/CD integration)
  - Best practices
  - Error handling
- Created `config-with-parameters-example.yaml` - Example configuration with YAML parameters
- Created `config-yaml-cli-params.yaml` - Comprehensive example showing YAML defaults with CLI override
- Updated `README.md` - Added feature to features list and usage section
- Created shell scripts demonstrating usage patterns

## Usage Examples

### Basic Usage - YAML Only
```yaml
# config.yaml
parameters:
  environment: "dev"
  region: "us-east-1"
```
```bash
# Uses YAML defaults
blobbridge config.yaml
```

### Basic Usage - CLI Override
```bash
# Override YAML defaults
blobbridge config.yaml --param environment=production --param region=eu-west-1
```

### Multiple Parameters
```bash
blobbridge config.yaml \
  --param environment=prod \
  --param year=2024 \
  --param month=01 \
  --param startDate=2024-01-01 \
  --param endDate=2024-01-31
```

### Hybrid Approach (Recommended)
```yaml
# config.yaml - Define defaults
parameters:
  environment: "dev"
  region: "us-east-1"
  year: "2024"
  status: "completed"
```
```bash
# Override only what's needed for production
blobbridge config.yaml \
  --param environment=production \
  --param region=eu-west-1
# Result: environment=production (CLI), region=eu-west-1 (CLI), 
#         year=2024 (YAML), status=completed (YAML)
```

### In Configuration
```yaml
exports:
  - sourceName: "db"
    query: |
      SELECT * FROM Orders
      WHERE OrderDate >= '{{ parameters.startDate }}'
        AND Region = '{{ parameters.region }}'
    destinationName: "storage"
    outputName: "data/{{ parameters.environment }}/orders-{{ utcNow.date }}.parquet"
    format: "parquet"
```

## Template Variable Access

Parameters are accessible in all template contexts:
- `{{ parameters.environment }}` - Access custom parameter
- `{{ parameters.year }}` - Access custom parameter
- Combined with built-in variables: `{{ parameters.region }}/{{ utcNow.date }}`

## Backward Compatibility

✅ **100% backward compatible** - Custom parameters are optional
- Existing configurations work without changes
- If no `--param` provided, empty dictionary is passed
- Templates without `{{ parameters.* }}` continue to work

## Testing

✅ **Build successful** - All code compiles without errors
- Updated all handler implementations
- Interface changes propagated correctly
- No breaking changes to existing code

## Benefits

1. **Dual Configuration**: Define defaults in YAML, override at runtime via CLI
2. **Environment Flexibility**: Same config file for dev/staging/prod with CLI overrides
3. **CI/CD Integration**: Pass dynamic values from pipeline variables while keeping base config in YAML
4. **Reduced Duplication**: Single YAML file instead of multiple environment-specific files
5. **Security**: Keep environment-specific secrets out of YAML, pass via CLI
6. **Developer Experience**: Sensible defaults in YAML, override only what's needed
7. **Date Partitioning**: YAML defines structure, CLI provides runtime dates
8. **Regional Deployments**: Base config in YAML, region-specific overrides via CLI
9. **Dynamic Queries**: Parameter-driven SQL filtering from YAML or CLI
10. **Flexibility**: Choose YAML-only, CLI-only, or hybrid approach based on use case

## Parameter Priority Rules

```
Command Line (--param) > YAML Configuration (parameters:)
```

**Example:**
```yaml
# config.yaml
parameters:
  env: "dev"
  region: "us-east"
```
```bash
blobbridge config.yaml --param env=prod
# Result: env=prod (CLI wins), region=us-east (from YAML)
```

## Console Output

When running with parameters, the console shows parameter sources:

```
Custom parameters:
  env = prod (from CLI)
  region = us-east (from YAML)
  year = 2024 (from YAML)
```

This helps visualize which parameters were overridden and which came from YAML defaults.

## Next Steps (Optional Enhancements)

Potential future improvements:
1. Parameter validation (required parameters, types, regex patterns)
2. Default parameter values in configuration file
3. Environment variable expansion in parameter values
4. Parameter file support (`--param-file params.json`)
5. Interactive parameter prompts for missing values
