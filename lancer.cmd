@echo off
rem Recompile puis lance l outil (SDK .NET 10 requis)
dotnet publish "%~dp0src\ManagerChildren" -c Release -o "%~dp0dist" -v quiet --nologo
if errorlevel 1 (echo Compilation impossible : l outil est-il deja ouvert ? & pause & exit /b 1)
"%~dp0dist\fm27-manager-children.exe"
pause
