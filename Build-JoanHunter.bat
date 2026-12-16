
@echo off
setlocal

title JoanHunter Build

echo ==========================================
echo          JOANHUNTER BUILD
echo ==========================================
echo.

cd /d "%~dp0"

REM Configure .NET SDK 10 for Visual Studio MSBuild
set "DOTNET_MSBUILD_SDK_RESOLVER_SDKS_DIR=C:\Program Files\dotnet\sdk\10.0.404\Sdks"
set "DOTNET_MSBUILD_SDK_RESOLVER_SDKS_VER=10.0.404"
set "DOTNET_MSBUILD_SDK_RESOLVER_CLI_DIR=C:\Program Files\dotnet"

echo [1/2] Building Native DLL...
echo.

"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" JoanHunter.Native\JoanHunter.Native.vcxproj /p:Configuration=Debug /p:Platform=x64 /m

if errorlevel 1 goto BUILD_FAILED

echo.
echo [2/2] Building .NET App...
echo.

dotnet build JoanHunter.App\JoanHunter.App.csproj

if errorlevel 1 goto BUILD_FAILED

echo.
echo ==========================================
echo          BUILD SUCCEEDED
echo ==========================================
echo.
echo App:
echo JoanHunter.App\bin\Debug\net10.0-windows\JoanHunter.App.exe
echo.
echo Native:
echo JoanHunter.Native\x64\Debug\JoanHunter.Native.dll
echo.
pause
exit /b 0

:BUILD_FAILED
echo.
echo ==========================================
echo          BUILD FAILED
echo ==========================================
echo.
pause
exit /b 1
