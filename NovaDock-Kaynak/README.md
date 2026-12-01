# Nova Dock — Windows Liquid Glass Dock Kaynak Paketi

Yapılandırma Özeti:
- Arka Plan Efekti: DesktopAcrylic
- WS_EX_NOACTIVATE (Odak Koruması): Etkin
- Aktif İkon Paketi: Sequoia Cam
- WinUI 3 Dağıtım Modu: Bağımsız EXE (SelfContained + WindowsAppSDKSelfContained)

Hızlı Derleme Seçenekleri:
1. Visual Studio olmadan: WinUI3\Derle.bat dosyasına çift tıklayın (.NET 8 SDK yoksa winget ile kurar ve MacMenuBar.exe üretir).
2. Bilgisayara hiçbir şey kurmadan: Bu paketi bir GitHub reposuna yükleyin; Actions sekmesinden "Build Nova Dock (Windows x64)" çalıştırıp hazır EXE klasörünü indirin.

Klasörler:
- WinUI3/: App.xaml, App.xaml.cs, DockWindow.xaml, DockWindow.xaml.cs, app.manifest, MacMenuBar.csproj, DEPLOYMENT.md, Derle.bat
  - WinUI3/Assets/: Square44x44Logo.png
  - WinUI3/Helpers/: WindowHelper.cs, ShellIconHelper.cs
- .github/workflows/build-windows.yml: Bulut üzerinden otomatik EXE derleme iş akışı
- WPF/: DockWindow.xaml, DockWindow.xaml.cs
- Win32_CPP/: NovaDock.cpp
- Icons/sequoia/: finder.svg, vscode.svg, notepad.svg, terminal.svg, spotlight.svg, wifi.svg
