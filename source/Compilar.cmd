@echo off
cd /d "%~dp0"
dotnet publish DQMJoker3Pro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o Publicado
if errorlevel 1 (echo Error. Comprueba que tienes instalado el SDK de .NET 10.) else (echo Listo. Abre Publicado\DQMJoker3Pro.exe)
pause
