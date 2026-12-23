@echo off
REM ============================================================
REM  HashCalc build script
REM  Uses the C# compiler built into Windows (.NET Framework).
REM  No additional installation required.
REM  Double-click this file, or run it from a command prompt.
REM ============================================================
setlocal
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] csc.exe not found.
    exit /b 1
)

echo Using compiler: %CSC%
echo.

"%CSC%" /nologo /target:winexe /platform:anycpu ^
    /out:HashCalc.exe ^
    /win32manifest:app.manifest ^
    /win32icon:HashCalc.ico ^
    /resource:icon256.ico,icon256.ico ^
    /reference:System.dll ^
    /reference:System.Core.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    AssemblyInfo.cs HashCore.cs Lang.cs MainForm.cs Program.cs

if %errorlevel%==0 (
    echo.
    echo [OK] HashCalc.exe generated.
) else (
    echo.
    echo [FAILED] See messages above.
    exit /b 1
)
endlocal