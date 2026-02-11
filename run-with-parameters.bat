@echo off
REM Example batch script showing how to use custom parameters with BlobBridge
REM This demonstrates passing parameters from environment variables or command line

REM Set default values or read from environment
if "%ENVIRONMENT%"=="" set ENVIRONMENT=dev
if "%REGION%"=="" set REGION=us-east-1

REM Get current date components
for /f "tokens=1-3 delims=/-" %%a in ('date /t') do (
  set MONTH=%%a
  set DAY=%%b
  set YEAR=%%c
)

REM Calculate dates
set START_DATE=%YEAR%-%MONTH%-01
set END_DATE=%YEAR%-%MONTH%-%DAY%

REM Display parameters being used
echo ======================================
echo BlobBridge Export with Custom Parameters
echo ======================================
echo Environment: %ENVIRONMENT%
echo Region:      %REGION%
echo Year:        %YEAR%
echo Month:       %MONTH%
echo Start Date:  %START_DATE%
echo End Date:    %END_DATE%
echo ======================================
echo.

REM Run BlobBridge with custom parameters
blobbridge.exe config.yaml ^
  --param environment=%ENVIRONMENT% ^
  --param region=%REGION% ^
  --param year=%YEAR% ^
  --param month=%MONTH% ^
  --param day=%DAY% ^
  --param startDate=%START_DATE% ^
  --param endDate=%END_DATE%

REM Check exit code
if %ERRORLEVEL% EQU 0 (
  echo.
  echo ^✓ Export completed successfully
) else (
  echo.
  echo ^✗ Export failed
  exit /b 1
)
