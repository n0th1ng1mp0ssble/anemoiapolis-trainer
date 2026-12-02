@echo off
setlocal EnableDelayedExpansion
chcp 65001 >nul
title Anemoiapolis 修改器启动器

rem ---------------------------------------------------------------------------
rem  Anemoiapolis Chapter 1 trainer launcher
rem  1. finds the game folder (argument, default path, or Steam library scan)
rem  2. installs BepInEx + the trainer plugin next to the game exe
rem  3. starts the game
rem ---------------------------------------------------------------------------

set "HERE=%~dp0"
set "GAME=%~1"
set "GAMEEXE=AnemoiapolisChapter1.exe"

if not "%GAME%"=="" goto :have_game
set "GAME=D:\steam\steamapps\common\AnemoiapolisChapter1"
if exist "%GAME%\%GAMEEXE%" goto :have_game

echo 未找到默认路径，正在扫描 Steam 库...
for %%D in (C D E F G H) do (
    if exist "%%D:\steam\steamapps\common\AnemoiapolisChapter1\%GAMEEXE%" (
        set "GAME=%%D:\steam\steamapps\common\AnemoiapolisChapter1"
        goto :have_game
    )
    if exist "%%D:\SteamLibrary\steamapps\common\AnemoiapolisChapter1\%GAMEEXE%" (
        set "GAME=%%D:\SteamLibrary\steamapps\common\AnemoiapolisChapter1"
        goto :have_game
    )
    if exist "%%D:\Program Files (x86)\Steam\steamapps\common\AnemoiapolisChapter1\%GAMEEXE%" (
        set "GAME=%%D:\Program Files (x86)\Steam\steamapps\common\AnemoiapolisChapter1"
        goto :have_game
    )
)

echo.
echo [错误] 没有找到游戏目录。
echo 请把游戏路径作为参数传入，例如：
echo   启动修改器.bat "D:\steam\steamapps\common\AnemoiapolisChapter1"
echo.
pause
exit /b 1

:have_game
if not exist "%GAME%\%GAMEEXE%" (
    echo [错误] 目录中没有 %GAMEEXE% : %GAME%
    pause
    exit /b 1
)

echo 游戏目录: %GAME%
echo.

rem ---- 1. install BepInEx ---------------------------------------------------
if exist "%HERE%BepInEx\core\BepInEx.dll" (
    echo [1/3] 正在部署加载器...
    copy /Y "%HERE%winhttp.dll" "%GAME%\" >nul
    copy /Y "%HERE%doorstop_config.ini" "%GAME%\" >nul
    copy /Y "%HERE%.doorstop_version" "%GAME%\" >nul
    xcopy /E /I /Y /Q "%HERE%BepInEx" "%GAME%\BepInEx" >nul
    echo       完成
) else (
    echo [1/3] 跳过部署（BepInEx 已安装或安装文件缺失）
)

rem ---- 2. install trainer plugin -------------------------------------------
if exist "%HERE%BepInEx\plugins\AnemoiaTrainer.dll" (
    echo [2/3] 正在部署修改器插件...
    if not exist "%GAME%\BepInEx\plugins" mkdir "%GAME%\BepInEx\plugins"
    copy /Y "%HERE%BepInEx\plugins\AnemoiaTrainer.dll" "%GAME%\BepInEx\plugins\" >nul
    if exist "%HERE%trainer.cfg" copy /Y "%HERE%trainer.cfg" "%GAME%\" >nul
    echo       完成
) else (
    echo [2/3] 未找到 AnemoiaTrainer.dll
)

rem ---- 3. launch ------------------------------------------------------------
echo [3/3] 正在启动游戏...
set "STEAM=%~1"
if "%STEAM%"=="" (
    where /q steammain.exe 2>nul
)
start "" /D "%GAME%" "%GAME%\%GAMEEXE%"

echo.
echo 已启动。进入关卡后按 M 打开修改器菜单（打开时自动释放鼠标）。
echo   M 菜单   F 穿墙   G 复制   N 主菜单   菜单「场景」页可直接换关卡
echo.
timeout /t 5 >nul
exit /b 0

