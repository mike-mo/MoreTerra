@ECHO OFF
if "%~1"=="" (
    echo Error: Missing arguments. See MoreTerraNoGui.bat --help for usage. 1>&2
    exit /b 1
)
rem Use the console host so cmd preserves redirected stdout and stderr for scheduled jobs.
setlocal
set "host=%ProgramW6432%\dotnet\dotnet.exe"
if defined DOTNET_ROOT set "host=%DOTNET_ROOT%\dotnet.exe"
if defined DOTNET_ROOT_X64 set "host=%DOTNET_ROOT_X64%\dotnet.exe"
if not exist "%host%" goto apphost
"%host%" "%~dp0MoreTerra.dll" %*
exit /b %errorlevel%
:apphost
"%~dp0MoreTerra.exe" %*
exit /b %errorlevel%