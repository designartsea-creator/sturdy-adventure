# Nova Dock — WinUI 3 Dağıtım ve Paketleme Rehberi

## 1. Seçenek: Bağımsız (Self-Contained) .exe Olarak Derleme (Önerilen)

Uygulama yalnızca yüzen alt **Nova Dock** penceresini (`DockWindow`) ve Sistem Tepsisi ikonunu içerir; hedef bilgisayarda .NET veya Windows App Runtime kurulumu gerektirmeyen **Paketlenmemiş (Unpackaged) Self-Contained** yöntem önerilir.

### Yayınlama Komutu (64-bit Windows)
```powershell
dotnet publish MacMenuBar.csproj -c Release -r win-x64 -p:Platform=x64 --self-contained true -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -p:PublishTrimmed=false -p:GenerateAppxPackageOnBuild=false -o .\publish
```

- **Çıktı Konumu:** `publish\MacMenuBar.exe`
- **Hızlı Yol:** `WinUI3\Derle.bat` dosyasına çift tıklamanız yeterlidir.

---

## 2. Seçenek: MSIX Yükleyici Paketi Olarak Derleme

1. Visual Studio Çözüm Gezgini'nden projeye sağ tıklayın -> **Paketle ve Yayımla (Package and Publish)** -> **Uygulama Paketleri Oluştur (Create App Packages)**.
2. **Dışarıdan Yükleme (Sideloading)** seçeneğini seçip `x64` mimarisi için `.msix` paketini üretin.