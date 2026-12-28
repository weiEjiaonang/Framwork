@echo off
setlocal
cd /d "%~dp0"
dotnet "..\Tools\Luban\Luban.dll" ^
  --conf luban.conf ^
  -t client ^
  -c cs-bin ^
  -d bin ^
  -x cs-bin.outputCodeDir=..\Assets\Scripts\Config\Gen ^
  -x bin.outputDataDir=..\Assets\RawResources\Config
if errorlevel 1 exit /b %errorlevel%
