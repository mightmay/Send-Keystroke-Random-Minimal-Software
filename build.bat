@echo off
setlocal
echo ========================================================
echo   Compiling ClipTyper - Standalone Keystroke Sender
echo ========================================================

set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo Error: Could not locate Windows native C# compiler at:
    echo %CSC%
    pause
    exit /b 1
)

"%CSC%" /nologo /target:winexe /optimize /platform:anycpu /win32manifest:app.manifest /win32icon:app.ico /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:ClipTyper.exe src\NativeMethods.cs src\TypingEngine.cs src\CountdownOverlay.cs src\MainForm.cs src\Program.cs

if %ERRORLEVEL% EQU 0 (
    echo [SUCCESS] ClipTyper.exe compiled successfully!
    echo Size:
    for %%I in (ClipTyper.exe) do echo %%~zI bytes
) else (
    echo [FAILED] Compilation failed with error code %ERRORLEVEL%.
)

pause
