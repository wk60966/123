@echo off
setlocal
pushd "%~dp0" || exit /b 1
chcp 65001 >nul
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "log=Check-And-Test.log"
echo [1/4] Проверяем SDK и восстанавливаем зависимости...
echo Version 100.0 - Windows build and tests >"%log%"
ver >>"%log%"
dotnet --info >>"%log%" 2>&1
if errorlevel 1 goto failed
echo === Restore === >>"%log%"
dotnet restore "Winter.sln" >>"%log%" 2>&1
if errorlevel 1 goto failed
echo [2/4] Сборка приложения Release...
echo === WPF Release === >>"%log%"
dotnet build "Winter.sln" -c Release --no-restore >>"%log%" 2>&1
if errorlevel 1 goto failed
dotnet run --project Lab\Lab.csproj -c Release --no-build -- 100 >>"%log%" 2>&1
if errorlevel 1 goto failed
echo [3/4] Проверяем WPF, привязки, графику и встроенные ресурсы...
echo === WPF view verification === >>"%log%"
if exist "Views-check.log" del /q "Views-check.log"
if exist "Views-check.log" goto failed
dotnet "bin\Release\net10.0-windows10.0.19041.0\NovogodniyRabochiyStol.dll" --verify-views >>"%log%" 2>&1
if errorlevel 1 goto failed
if not errorlevel 0 goto failed
if not exist "Views-check.log" goto failed
findstr /b /c:"OK. WPF 100.0," "Views-check.log" >nul
if errorlevel 1 goto failed
echo [4/4] Запускаем автоматические тесты...
echo === Tests === >>"%log%"
if exist "TestResults\Release.trx" del /q "TestResults\Release.trx"
if exist "TestResults\Release.trx" goto failed
dotnet test "Tests\Winter.Tests.csproj" -c Release --no-restore --logger "console;verbosity=normal" --logger "trx;LogFileName=Release.trx" --results-directory "TestResults" >>"%log%" 2>&1
if errorlevel 1 goto failed
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $t = [xml](Get-Content -LiteralPath 'TestResults\Release.trx' -Raw -Encoding UTF8); $c = $t.TestRun.ResultSummary.Counters; if ([int]$c.passed -ne 462 -or [int]$c.total -ne [int]$c.passed) { Write-Output 'Unexpected test count or skipped tests'; exit 1 }" >>"%log%" 2>&1
if errorlevel 1 goto failed
echo SUCCESS - Release build, views and tests. Windows desktop integration requires a manual check. >>"%log%"
echo УСПЕХ. Сборка, представления и тесты прошли проверку. Число успешных тестов — 462.
echo Отчёты в Check-And-Test.log, Views-check.log и TestResults\Release.trx
echo Проверки Explorer и восстановления обоев проводятся отдельно.
set "result=0"
goto finish
:failed
echo FAILED - see preceding diagnostics. >>"%log%"
echo ОШИБКА. Проверьте .NET 10 SDK и подключение к NuGet при первой сборке.
echo Подробности в Check-And-Test.log и Views-check.log
type "%log%"
set "result=1"
:finish
popd
if /I not "%~1"=="--no-pause" pause
exit /b %result%
