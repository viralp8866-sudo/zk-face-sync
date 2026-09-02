@echo off
echo ===================================================
echo  Building ZK Face Data Sync Bridge
echo ===================================================

set CSC32=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
set CSC64=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe

echo [*] Compiling ZKFaceSync.exe (x86 - Pure GUI)...
%CSC32% /nologo /target:winexe /platform:x86 /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:ZKFaceSync.exe src\*.cs
if %ERRORLEVEL% NEQ 0 (
    echo [!] Build failed for x86.
    exit /b %ERRORLEVEL%
)

echo [*] Compiling ZKFaceSync_x64.exe (x64 - Pure GUI)...
%CSC64% /nologo /target:winexe /platform:x64 /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:ZKFaceSync_x64.exe src\*.cs

echo [*] Compiling ZKFaceProbe.exe (x86)...
%CSC32% /nologo /target:exe /platform:x86 /out:ZKFaceProbe.exe ZKFaceProbe.cs

echo [*] Compiling ZKFaceProbe_x64.exe (x64)...
%CSC64% /nologo /target:exe /platform:x64 /out:ZKFaceProbe_x64.exe ZKFaceProbe.cs

echo.
echo [+] All binaries compiled successfully!
echo   - ZKFaceSync.exe (Recommended for 32-bit ZKEMKeeper)
echo   - ZKFaceSync_x64.exe
echo   - ZKFaceProbe.exe
echo   - ZKFaceProbe_x64.exe
echo ===================================================