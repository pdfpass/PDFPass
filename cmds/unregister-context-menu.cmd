@echo off
setlocal

call :delete_key "HKCU\Software\Classes\SystemFileAssociations\.pdf\shell\PDFPass.PDF" || exit /b 1
call :delete_key "HKCU\Software\Classes\Applications\PDFPass.exe" || exit /b 1
call :delete_key "HKCU\Software\Classes\.pdf\OpenWithList\PDFPass.exe" || exit /b 1
exit /b 0

:delete_key
REG QUERY "%~1" >nul 2>&1 || exit /b 0
REG DELETE "%~1" /f >nul
exit /b %ERRORLEVEL%
