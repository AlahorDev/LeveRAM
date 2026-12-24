@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize /win32icon:LeveRAM.ico /win32manifest:src\app.manifest /resource:CHANGELOG.md,novidades /r:System.Management.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll /out:LeveRAM.exe src\*.cs
if errorlevel 1 (pause) else (echo Pronto: LeveRAM.exe)
