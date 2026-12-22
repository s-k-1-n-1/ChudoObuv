@echo off
chcp 65001 >nul
cd /d "%~dp0"
dotnet run --project Source\ChudoObuv.csproj
if errorlevel 1 pause
