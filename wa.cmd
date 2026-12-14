@echo off
rem Runs the wa tool from anywhere; its default files are in this repo's data folder.
set "WATOOL_DATA=%~dp0data"
dotnet run --project "%~dp0src\WaTool" -c Release -v q -- %*
