@echo off
setlocal

rem Re Tally launcher.
rem The machine has no system-wide .NET 10 runtime, so the app is started with the
rem project-local SDK in .dotnet discovered through DOTNET_ROOT.

set "ROOT=%~dp0"
set "DOTNET_ROOT=%ROOT%.dotnet"
set "DOTNET_ROOT_X64=%ROOT%.dotnet"
set "EXE=%ROOT%src\ReTally.Desktop\bin\Debug\net10.0-windows\ReTally.exe"

if not exist "%EXE%" (
    echo Re Tally has not been built yet.
    echo.
    echo Build it first:
    echo     "%ROOT%.dotnet\dotnet.exe" build "%ROOT%ReTally.slnx"
    echo.
    pause
    exit /b 1
)

start "" "%EXE%"
exit /b 0
