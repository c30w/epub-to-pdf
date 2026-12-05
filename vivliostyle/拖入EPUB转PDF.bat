@echo off
chcp 65001 >nul
if "%~1"=="" (
    echo Please drag and drop EPUB file^(s^) or folder^(s^) onto this .bat file.
    pause
    exit /b
)

:loop
if "%~1"=="" goto done
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0convert-vivliostyle.ps1" -InputPath "%~1" -Device all
shift
goto loop

:done
echo.
echo ========================================
echo All files processed!
echo ========================================
pause