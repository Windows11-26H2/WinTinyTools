@echo off
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc

if not exist "bin" mkdir "bin"

echo [1/3] Compiling Core.cs
"%CSC%" /nologo /target:library /out:"bin\WinTinyTools.Core.dll" /r:System.dll /r:System.Core.dll /optimize+ "src\Core.cs" "src\Lang.cs"
if errorlevel 1 goto fail

echo [2/3] Compiling App.cs
"%CSC%" /nologo /target:winexe /out:"bin\WinTinyTools.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:"bin\WinTinyTools.Core.dll" /win32icon:"res\app.ico" /win32manifest:"res\app.manifest" /optimize+ "src\App.cs" "src\AssemblyInfo.App.cs"
if errorlevel 1 goto fail

echo [3/3] Packing installer
"%CSC%" /nologo /target:winexe /out:"bin\WinTinyTools-Setup.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /win32icon:"res\app.ico" /win32manifest:"res\setup.manifest" /resource:bin\WinTinyTools.exe,payload_app.exe /resource:bin\WinTinyTools.Core.dll,payload_core.dll /optimize+ "src\Setup.cs" "src\Lang.cs" "src\AssemblyInfo.Setup.cs"
if errorlevel 1 goto fail

copy /y "bin\WinTinyTools-Setup.exe" "WinTinyTools-Setup.exe" >nul

echo.
echo Build OK:
echo   bin\WinTinyTools.exe         the app
echo   bin\WinTinyTools.Core.dll    core library
echo   bin\WinTinyTools-Setup.exe   one-file installer
pause
exit /b 0

:nocsc
echo csc.exe not found. .NET Framework 4.x is required.
pause
exit /b 1

:fail
echo.
echo Build failed. See the errors above.
pause
exit /b 1
