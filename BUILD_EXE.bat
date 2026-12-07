@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
echo ===============================================
echo       LECUS UTILITY - SELF-CONTAINED BUILDER
echo ===============================================
where dotnet >nul 2>nul
if errorlevel 1 (
  echo [ERROR] .NET 8 SDK is required on the BUILD computer.
  echo This SDK is NOT required on computers where the finished Setup.exe is installed.
  echo https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
echo [1/4] Restoring packages...
dotnet restore LecusUtility.csproj
if errorlevel 1 goto fail
echo [2/4] Publishing self-contained single-file Windows x64 app...
dotnet publish LecusUtility.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o "%~dp0dist"
if errorlevel 1 goto fail
if not exist "%~dp0dist\LecusUtility.exe" (
  echo [ERROR] Published EXE was not found.
  goto fail
)
echo [3/4] Checking Inno Setup compiler...
set "ISCC="
for %%P in ("%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" "%ProgramFiles%\Inno Setup 6\ISCC.exe") do if exist "%%~P" set "ISCC=%%~P"
if not defined ISCC (
  echo [ERROR] Inno Setup 6 compiler not found on the BUILD computer.
  echo Install Inno Setup 6 only on the computer used to create the installer.
  echo The end user will NOT need Inno Setup or .NET.
  echo The standalone application is available at dist\LecusUtility.exe
  pause
  exit /b 2
)
echo [4/4] Creating installer...
"%ISCC%" "%~dp0installer\LECUS_UTILITY.iss"
if errorlevel 1 goto fail
echo.
echo SUCCESS!
echo App: %~dp0dist\LecusUtility.exe
echo Installer: %~dp0dist-installer\LECUS_UTILITY_Setup.exe
pause
exit /b 0
:fail
echo.
echo [ERROR] Build failed. Copy the full error text and send it.
pause
exit /b 1
