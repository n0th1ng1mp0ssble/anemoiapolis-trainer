@echo off
rem Builds AnemoiaTrainer.dll as a BepInEx 5 plugin against the game's own
rem runtime assemblies plus BepInEx.dll.
setlocal
set ROOT=%~dp0..\..
set GAME=D:\steam\steamapps\common\AnemoiapolisChapter1
set MANAGED=%GAME%\AnemoiapolisChapter1_Data\Managed
set CORE=%GAME%\BepInEx\core
set DOTNET=%ROOT%\build\dotnet\dotnet.exe
set CSC=%ROOT%\build\dotnet\sdk\8.0.428\Roslyn\bincore\csc.dll
set OUT=%ROOT%\build\AnemoiaTrainer.dll

set DOTNET_CLI_HOME=%ROOT%\build\home
set TEMP=%ROOT%\tmpip
set TMP=%ROOT%\tmpip

"%DOTNET%" "%CSC%" /nologo /t:library /nostdlib+ /noconfig /optimize+ /platform:x64 ^
  /langversion:7.3 /out:"%OUT%" ^
  /r:"%ROOT%\build\refs\mscorlib.dll" ^
  /r:"%ROOT%\build\refs\netstandard.dll" ^
  /r:"%ROOT%\build\refs\framework_System.dll" ^
  /r:"%MANAGED%\UnityEngine.dll" ^
  /r:"%MANAGED%\UnityEngine.CoreModule.dll" ^
  /r:"%MANAGED%\UnityEngine.PhysicsModule.dll" ^
  /r:"%MANAGED%\UnityEngine.IMGUIModule.dll" ^
  /r:"%MANAGED%\UnityEngine.InputLegacyModule.dll" ^
  /r:"%MANAGED%\UnityEngine.UIModule.dll" ^
  /r:"%MANAGED%\UnityEngine.UI.dll" ^
  /r:"%MANAGED%\UnityEngine.AudioModule.dll" ^
  /r:"%MANAGED%\UnityEngine.TextRenderingModule.dll" ^
  /r:"%MANAGED%\Unity.RenderPipelines.Core.Runtime.dll" ^
  /r:"%MANAGED%\Unity.RenderPipelines.HighDefinition.Runtime.dll" ^
  /r:"%MANAGED%\UnityEngine.ParticleSystemModule.dll" ^
  /r:"%MANAGED%\Unity.InputSystem.dll" ^
  /r:"%CORE%\BepInEx.dll" ^
  %~dp0*.cs

if errorlevel 1 (
  echo BUILD FAILED
  exit /b 1
)
echo Built %OUT%
endlocal
