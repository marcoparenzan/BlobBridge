# Custom Parameters - Quick Reference

## ✨ New Feature: YAML + CLI Parameters with Override

You can now define parameters in **both** YAML configuration and command line, with **CLI taking precedence**.

## Quick Examples

### 1️⃣ YAML Only (Defaults)
```yaml
parameters:
  environment: "dev"
  region: "us-east-1"
```
```bash
blobbridge config.yaml
# Uses: environment=dev, region=us-east-1
```

### 2️⃣ CLI Only (No YAML parameters)
```bash
blobbridge config.yaml --param environment=prod --param region=eu-west-1
# Uses: environment=prod, region=eu-west-1
```

### 3️⃣ Hybrid (YAML + CLI) - RECOMMENDED ⭐
```yaml
parameters:
  environment: "dev"
  region: "us-east-1"
  year: "2024"
  status: "completed"
```
```bash
blobbridge config.yaml --param environment=prod --param region=eu-west-1
# Result:
# - environment: "prod" (CLI override)
# - region: "eu-west-1" (CLI override)
# - year: "2024" (from YAML)
# - status: "completed" (from YAML)
```

## Priority Rules

```
CLI (--param) > YAML (parameters:)
```

CLI parameters **always win** over YAML parameters with the same key.

## Use in Templates

All parameters are available as `{{ parameters.keyName }}`:

```yaml
exports:
  - query: |
      SELECT * FROM Orders
      WHERE Region = '{{ parameters.region }}'
        AND Status = '{{ parameters.status }}'
    outputName: "data/{{ parameters.environment }}/orders.parquet"
```

## Console Output

Parameters show their source:
```
Custom parameters:
  environment = prod (from CLI)
  region = us-east-1 (from YAML)
  year = 2024 (from YAML)
```

## Benefits

✅ **Single config file** for all environments  
✅ **Sensible defaults** in YAML  
✅ **Runtime flexibility** with CLI  
✅ **CI/CD friendly** - pass secrets via CLI  
✅ **No duplication** - override only what's needed  

## Example Workflows

### Development
```bash
# Use all defaults from YAML
blobbridge config.yaml
```

### Staging
```bash
# Override just environment
blobbridge config.yaml --param environment=staging
```

### Production
```bash
# Override environment and region
blobbridge config.yaml \
  --param environment=production \
  --param region=eu-west-1
```

### CI/CD Pipeline
```bash
# YAML has defaults, pipeline provides dynamic values
blobbridge config.yaml \
  --param environment=${DEPLOY_ENV} \
  --param buildId=${BUILD_ID} \
  --param timestamp=$(date +%s)
```

## Files to Reference

- 📘 **CUSTOM-PARAMETERS.md** - Complete documentation
- 📄 **config-yaml-cli-params.yaml** - Full working example
- 📄 **config-with-parameters-example.yaml** - Basic example
- 🔧 **run-with-parameters.sh** - Shell script example
- 🔧 **run-with-parameters.bat** - Batch script example

## Migration from CLI-Only

If you currently use only CLI parameters:

**Before:**
```bash
blobbridge config.yaml \
  --param environment=dev \
  --param region=us-east-1 \
  --param year=2024 \
  --param status=completed
```

**After (recommended):**
```yaml
# config.yaml
parameters:
  environment: "dev"
  region: "us-east-1"
  year: "2024"
  status: "completed"
```
```bash
# Development - use defaults
blobbridge config.yaml

# Production - override only what's needed
blobbridge config.yaml --param environment=production
```

## 🚀 Try It Now!

```bash
# 1. Add parameters to your config.yaml
parameters:
  environment: "dev"
  myParam: "myValue"

# 2. Run with defaults
blobbridge config.yaml

# 3. Override from CLI
blobbridge config.yaml --param environment=prod
```

---

**Full documentation:** [CUSTOM-PARAMETERS.md](CUSTOM-PARAMETERS.md)
