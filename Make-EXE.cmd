@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist "Winter.csproj" (
  echo Положите этот файл в папку Winter, рядом с Winter.csproj
  pause & exit /b 1
)
if exist "%USERPROFILE%\dotnet\dotnet.exe" (
  set "DOTNET_ROOT=%USERPROFILE%\dotnet"
  set "PATH=%USERPROFILE%\dotnet;%PATH%"
)
dotnet --list-sdks 2>nul | findstr /b "10." >nul
if errorlevel 1 (
  echo Не найден .NET 10 SDK. Установите SDK x64 и запустите файл снова:
  echo https://dotnet.microsoft.com/download/dotnet/10.0
  pause & exit /b 1
)
echo Собираю EXE. Первый раз нужен интернет, это займёт несколько минут...
dotnet publish "Winter.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "publish" > build.log 2>&1
if errorlevel 1 (
  type build.log
  echo ОШИБКА. Пришлите файл build.log
  pause & exit /b 1
)
echo ГОТОВО: publish\NovogodniyRabochiyStol.exe
start "" explorer "%~dp0publish"
pause
