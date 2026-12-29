@echo off
cd /d "%~dp0backend\PharmaSmart.SalesBilling.Api"
dotnet restore
dotnet run
pause
