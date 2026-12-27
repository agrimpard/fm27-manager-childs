@echo off
rem Compile et installe le plugin et son outil. FM doit etre ferme. SDK .NET 10 et BepInEx 6 requis.
set "GAME=C:\Program Files (x86)\Steam\steamapps\common\Football Manager 27"
if not "%~1"=="" set "GAME=%~1"
set "DEST=%GAME%\BepInEx\plugins\ManagerChildren"
dotnet publish "%~dp0src\ManagerChildren" -c Release -o "%DEST%\tool" -v quiet --nologo || goto :fail
dotnet build "%~dp0src\ManagerChildren.Plugin" -c Release "-p:GameDir=%GAME%" -v quiet --nologo || goto :fail
copy /y "%~dp0src\ManagerChildren.Plugin\bin\Release\net6.0\FM27.ManagerChildren.dll" "%DEST%" >nul || goto :fail
echo Installe.
pause
exit /b 0
:fail
echo Echec : FM est-il bien ferme ?
pause
exit /b 1
