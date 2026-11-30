@echo off
setlocal

set "TARGET_PATH=%~dp0PDFPass.exe"
set "SHORTCUT_NAME=PDFPass"
set "SHORTCUT_PATH=%USERPROFILE%\Desktop\%SHORTCUT_NAME%.lnk"

powershell -NoProfile -Command "$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut($env:SHORTCUT_PATH); $s.TargetPath = $env:TARGET_PATH; $s.Save()" || exit /b 1

echo Shortcut created on the desktop.
pause
