#!/bin/bash

# Example script showing how to use custom parameters with BlobBridge
# This demonstrates passing parameters from environment variables or command line

# Set default values or read from environment
ENVIRONMENT=${ENVIRONMENT:-dev}
REGION=${REGION:-us-east-1}
YEAR=$(date +%Y)
MONTH=$(date +%m)
DAY=$(date +%d)
START_DATE="${YEAR}-${MONTH}-01"
END_DATE=$(date +%Y-%m-%d)

# Display parameters being used
echo "======================================"
echo "BlobBridge Export with Custom Parameters"
echo "======================================"
echo "Environment: $ENVIRONMENT"
echo "Region:      $REGION"
echo "Year:        $YEAR"
echo "Month:       $MONTH"
echo "Start Date:  $START_DATE"
echo "End Date:    $END_DATE"
echo "======================================"
echo ""

# Run BlobBridge with custom parameters
blobbridge config.yaml \
  --param environment=$ENVIRONMENT \
  --param region=$REGION \
  --param year=$YEAR \
  --param month=$MONTH \
  --param day=$DAY \
  --param startDate=$START_DATE \
  --param endDate=$END_DATE

# Check exit code
if [ $? -eq 0 ]; then
  echo ""
  echo "✓ Export completed successfully"
else
  echo ""
  echo "✗ Export failed"
  exit 1
fi
