@echo off
setlocal
cd /d "%~dp0"
echo ==================================================
echo   Nova Dock - Bagimsiz EXE Derleyici
echo ==================================================
echo Klasor: "%cd%"
echo.

if not exist "MacMenuBar.csproj" goto :no_csproj

set "PATH=C:\Program Files\dotnet;%ProgramFiles%\dotnet;%PATH%"
where dotnet >nul 2>nul
if not errorlevel 1 goto :dotnet_ready

echo .NET 8 SDK bulunamadi. Winget ile yukleniyor...
where winget >nul 2>nul
if errorlevel 1 goto :no_dotnet

winget install Microsoft.DotNet.SDK.8 --accept-source-agreements --accept-package-agreements
set "PATH=C:\Program Files\dotnet;%ProgramFiles%\dotnet;%PATH%"
where dotnet >nul 2>nul
if errorlevel 1 goto :no_dotnet

:dotnet_ready
echo [1/3] .NET SDK surumu kontrol ediliyor...
dotnet --version
if errorlevel 1 goto :no_dotnet

echo.
echo [2/3] Eski gecici dosyalar temizleniyor ve NuGet paketleri indiriliyor...
if exist bin rd /s /q bin
if exist obj rd /s /q obj
dotnet restore MacMenuBar.csproj -r win-x64 -p:Platform=x64
if errorlevel 1 goto :restore_fail

echo.
echo [3/3] Derleme baslatiliyor - win-x64 Self-Contained...
del /q derleme.log >nul 2>nul
dotnet publish MacMenuBar.csproj -c Release -r win-x64 -p:Platform=x64 --self-contained true -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:PublishTrimmed=false -p:GenerateAppxPackageOnBuild=false -o ".\publish" "-flp:LogFile=derleme.log;Verbosity=normal" "-clp:ErrorsOnly;Summary"
if errorlevel 1 goto :publish_fail

:publish_ok
echo.
echo ==================================================
echo   BASARILI! MacMenuBar.exe hazir.
echo   Konum: "%cd%\publish\MacMenuBar.exe"
echo ==================================================
explorer "%cd%\publish"
pause
exit /b 0

:no_csproj
echo.
echo [HATA] MacMenuBar.csproj bulunamadi.
echo Lutfen NovaDock-Kaynak.zip dosyasini once bir klasore cikarin ve tekrar deneyin.
pause
exit /b 1

:no_dotnet
echo.
echo [HATA] .NET 8 SDK x64 bulunamadi veya kurulamadi.
echo Lutfen su adresten .NET 8 SDK x64 indirip kurun:
echo https://dotnet.microsoft.com/download/dotnet/8.0
pause
exit /b 1

:restore_fail
echo.
echo [HATA] NuGet paketleri indirilemedi. Internet baglantinizi kontrol edin.
pause
exit /b 1

:publish_fail
echo.
echo [HATA] Derleme basarisiz oldu. Yukaridaki hata satirini paylasin.
echo Tam hata kaydi WinUI3\derleme.log dosyasina yazildi.
pause
exit /b 1
