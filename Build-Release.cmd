@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
pushd "%~dp0" || exit /b 1
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "log=Release-publish.log"
set "exe=NovogodniyRabochiyStol.exe"
set "out=Release_Build"
set "stage=obj\package-%RANDOM%-%RANDOM%"
echo Windows x64 ^| .NET 10 ^| WPF >"%log%"
echo [1/4] Проверяем .NET SDK, представления и тесты...
call "%~dp0Check-And-Test.cmd" --no-pause
if errorlevel 1 goto tests
where dotnet >nul 2>&1
if errorlevel 1 goto sdk
dotnet --info >>"%log%" 2>&1
if errorlevel 1 goto sdk
if exist "%stage%" goto failed
echo Staging directory %stage% >>"%log%"
echo [2/4] Собираем автономную версию Windows x64...
echo При первой публикации может потребоваться интернет для загрузки пакетов.
dotnet publish "Winter.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -p:DebugType=embedded -p:DebugSymbols=true -o "%stage%" >>"%log%" 2>&1
if errorlevel 1 goto failed
if not exist "%stage%\%exe%" goto failed
echo [3/4] Проверяем автономный EXE, представления и встроенные ресурсы...
if not exist "%out%" mkdir "%out%"
if not exist "%out%\" goto failed
set "candidate=%out%\check-%RANDOM%-%RANDOM%.exe"
if exist "%candidate%" goto failed
copy /b "%stage%\%exe%" "%candidate%" >nul
if errorlevel 1 goto failed
if exist "Views-check.log" del /q "Views-check.log"
if exist "Views-check.log" goto invalid
start "" /wait "%CD%\%candidate%" --verify-views
if errorlevel 1 goto invalid
if not errorlevel 0 goto invalid
if not exist "Views-check.log" goto invalid
findstr /b /c:"OK. WPF 100.0," "Views-check.log" >nul
if errorlevel 1 goto invalid
echo [4/4] Проверяем переносимый комплект перед заменой выпуска...
set "kit=%stage%\kit"
mkdir "%kit%" || goto invalid
dotnet publish "Rescue\Rescue.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -o "%stage%\restore" >>"%log%" 2>&1
if errorlevel 1 goto invalid
copy /b "%stage%\restore\Polaris.Restore.exe" "%kit%\Polaris.Restore.exe" >nul || goto invalid
copy /b "%candidate%" "%kit%\%exe%" >nul || goto invalid
copy /b "Docs\START-HERE.txt" "%kit%\START-HERE.txt" >nul || goto invalid
copy /b "Tools\Start-Defense.cmd.txt" "%kit%\Start-Defense.cmd" >nul || goto invalid
powershell.exe -NoLogo -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $hash=(Get-FileHash -LiteralPath $env:candidate -Algorithm SHA256).Hash; ($hash+'  '+$env:exe) | Set-Content -LiteralPath (Join-Path $env:kit 'SHA256.txt') -Encoding ASCII; Write-Output $hash" >>"%log%" 2>&1
if errorlevel 1 goto invalid
call "%kit%\Start-Defense.cmd" --check-only >>"%log%" 2>&1
if errorlevel 1 goto invalid
powershell.exe -NoLogo -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; Add-Type -AssemblyName System.IO.Compression.FileSystem; $z=Join-Path $env:stage 'Defense_Kit.zip'; $names=@($env:exe,'Polaris.Restore.exe','SHA256.txt','START-HERE.txt','Start-Defense.cmd'); $files=@($names | ForEach-Object {Join-Path $env:kit $_}); Compress-Archive -LiteralPath $files -DestinationPath $z; $arc=[IO.Compression.ZipFile]::OpenRead([IO.Path]::GetFullPath($z)); try {if($arc.Entries.Count -ne 5){throw 'Wrong entry count'}; foreach($name in $names){$entry=$arc.GetEntry($name); if(!$entry){throw $name}; $stream=$entry.Open(); try {$hash=(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash} finally {$stream.Dispose()}; if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $env:kit $name) -Algorithm SHA256).Hash){throw $name}}} finally {$arc.Dispose()}; (Get-FileHash -LiteralPath $z -Algorithm SHA256).Hash" >>"%log%" 2>&1
if errorlevel 1 goto invalid
powershell.exe -NoLogo -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $src=[IO.Path]::GetFullPath($env:candidate); $dst=[IO.Path]::GetFullPath((Join-Path $env:out $env:exe)); $prev=[IO.Path]::GetFullPath((Join-Path $env:stage 'previous.exe')); $z=[IO.Path]::GetFullPath((Join-Path $env:stage 'Defense_Kit.zip')); $kit=[IO.Path]::GetFullPath((Join-Path $env:out 'Defense_Kit.zip')); $old=[IO.Path]::GetFullPath((Join-Path $env:stage 'previous.zip')); if((Get-FileHash -LiteralPath $src).Hash -ne (Get-FileHash -LiteralPath (Join-Path $env:kit $env:exe)).Hash){throw 'Candidate changed'}; $existing=[IO.File]::Exists($dst); if($existing){[IO.File]::Replace($src,$dst,$prev)}else{[IO.File]::Move($src,$dst)}; try {if([IO.File]::Exists($kit)){[IO.File]::Replace($z,$kit,$old)}else{[IO.File]::Move($z,$kit)}} catch {Write-Output 'ZIP update failed. Rolling back EXE.'; if($existing){[IO.File]::Replace($prev,$dst,$src)}else{[IO.File]::Move($dst,$src)}; throw}" >>"%log%" 2>&1
if errorlevel 1 goto invalid
if not exist "%out%\Defense_Kit.zip" goto failed
if not exist "%out%\%exe%" goto failed
echo Комплект для защиты в Release_Build\Defense_Kit.zip
echo.
echo ГОТОВО. Автономное приложение можно перенести на другой ПК с Windows x64.
echo "%CD%\%out%\%exe%"
echo Журнал публикации и SHA-256 в %log%
set "result=0"
goto finish
:invalid
if exist "%candidate%" del /q "%candidate%"
goto failed
:tests
echo Проверка не пройдена. Подробности в Check-And-Test.log >>"%log%"
goto failed
:sdk
echo Нужен .NET 10 SDK для Windows. Установите его с https://dotnet.microsoft.com/download/dotnet/10.0
:failed
echo.
echo ОШИБКА. Новый выпуск не подтверждён. Закройте старую версию и проверьте %log% и Views-check.log.
type "%log%"
set "result=1"
:finish
popd
if /I not "%~1"=="--no-pause" pause
exit /b %result%
