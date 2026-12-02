@echo off
setlocal EnableDelayedExpansion
chcp 936 >nul 2>&1
title Anemoiapolis Trainer Launcher

rem ---------------------------------------------------------------------------
rem  Anemoiapolis Chapter 1 trainer launcher (ASCII only, CRLF line endings)
rem  1. locates the game folder
rem  2. installs BepInEx + the trainer plugin next to the game exe
rem  3. starts the game
rem ---------------------------------------------------------------------------

set "HERE=%~dp0"
set "GAME=%~1"
set "GAMEEXE=AnemoiapolisChapter1.exe"

if not "%GAME%"=="" goto have_game

set "GAME=D:\steam\steamapps\common\AnemoiapolisChapter1"
if exist "%GAME%\%GAMEEXE%" goto have_game

echo Default path not found, scanning Steam libraries...
for %%D in (C D E F G H) do (
    if exist "%%D:\steam\steamapps\common\AnemoiapolisChapter1\%GAMEEXE%" (
        set "GAME=%%D:\steam\steamapps\common\AnemoiapolisChapter1"
        goto have_game
    )
    if exist "%%D:\SteamLibrary\steamapps\common\AnemoiapolisChapter1\%GAMEEXE%" (
        set "GAME=%%D:\SteamLibrary\steamapps\common\AnemoiapolisChapter1"
        goto have_game
    )
    if exist "%%D:\Program Files (x86)\Steam\steamapps\common\AnemoiapolisChapter1\%GAMEEXE%" (
        set "GAME=%%D:\Program Files (x86)\Steam\steamapps\common\AnemoiapolisChapter1"
        goto have_game
    )
)

echo.
echo [ERROR] Game folder not found.
echo Pass the path as an argument, for example:
echo    %~nx0 "D:\steam\steamapps\common\AnemoiapolisChapter1"
echo.
pause
exit /b 1

:have_game
if not exist "%GAME%\%GAMEEXE%" (
    echo [ERROR] No %GAMEEXE% in "%GAME%"
    pause
    exit /b 1
)

echo Game folder: %GAME%
echo.

rem Skip when this script already lives inside the game folder (nothing to copy).
if /I "%HERE%"=="%GAME%\" goto installed

if exist "%HERE%BepInEx\core\BepInEx.dll" (
    echo [1/3] Installing loader...
    copy /Y "%HERE%winhttp.dll" "%GAME%\" >nul
    copy /Y "%HERE%doorstop_config.ini" "%GAME%\" >nul
    copy /Y "%HERE%.doorstop_version" "%GAME%\" >nul
    xcopy /E /I /Y /Q "%HERE%BepInEx\core" "%GAME%\BepInEx\core" >nul
    echo       done
) else (
    echo [1/3] Skipped (no BepInEx payload next to this file)
    goto plugin
)

:plugin
if /I "%HERE%"=="%GAME%\" goto installed

if exist "%HERE%dist\AnemoiaTrainer.dll" (
    set "PLUGIN=%HERE%dist\AnemoiaTrainer.dll"
) else (
    set "PLUGIN=%HERE%BepInEx\plugins\AnemoiaTrainer.dll"
)
if not exist "!PLUGIN!" goto installed
if /I "%HERE%"=="%GAME%\" goto installed
echo [2/3] Installing trainer plugin...
if not exist "%GAME%\BepInEx\plugins" mkdir "%GAME%\BepInEx\plugins"
copy /Y "!PLUGIN!" "%GAME%\BepInEx\plugins\AnemoiaTrainer.dll" >nul
if exist "%HERE%dist\trainer.cfg" copy /Y "%HERE%dist\trainer.cfg" "%GAME%\trainer.cfg" >nul
if exist "%HERE%trainer.cfg" copy /Y "%HERE%trainer.cfg" "%GAME%\trainer.cfg" >nul
echo       done

:installed

echo [3/3] Starting game...
start "" /D "%GAME%" "%GAME%\%GAMEEXE%"

echo.
echo Started. Press M in game to open the trainer menu.
echo   M menu   F noclip   G clone   K light   N main menu
echo   Noclip: WASD move, Q up, E down, Shift boost
echo.
exit /b 0
