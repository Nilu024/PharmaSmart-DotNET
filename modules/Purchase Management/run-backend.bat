@echo off
cd /d "%~dp0backend\PharmaSmart.Api"
dotnet restore
dotnet run
pause
