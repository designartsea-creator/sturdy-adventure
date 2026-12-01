using MacMenuBar.Helpers;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using WinRT.Interop;

namespace MacMenuBar
{
    public sealed partial class DockWindow : Window
    {
        private IntPtr _hWnd;
        private AppWindow _appWindow;
        private DispatcherTimer _autoHideTimer;
        private bool _isDockVisible = true;
        private bool _isAutoHidden = false;
        private bool _isHiddenByFullscreen = false;
        private bool _isDisposed = false;

        private readonly Dictionary<FrameworkElement, float> _targetScales = new();
        private readonly Dictionary<FrameworkElement, float> _currentScales = new();
        private const double MaxScale = 1.65;
        private const double EffectRadius = 140.0;
        private const int WindowWidth = 680;
        private const int WindowHeight = 128; // 48px yukarı büyüme payı + 64px kapsül + 16px alt boşluk

        private const string RegistryPath = @"SOFTWARE\NovaDock";
        private const string StartupValueName = "NovaDock";

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        public DockWindow()
        {
            this.InitializeComponent();
            InitializeFloatingDock();
            PopulateDockIcons();
            LoadSavedSettings();

            // 60/120 FPS yumuşak kosinüs dalgası interpolasyonu
            CompositionTarget.Rendering += OnCompositionRendering;
            StartAutoHideWatcher();
            this.Closed += DockWindow_Closed;
        }

        private void InitializeFloatingDock()
        {
            _hWnd = WindowNative.GetWindowHandle(this);
            WindowId windowId = Win32Interop.GetWindowIdFromWindow(_hWnd);
            _appWindow = AppWindow.GetFromWindowId(windowId);

            // Alt+Tab, Win+Tab ve Görev Çubuğundan gizle
            _appWindow.IsShownInSwitchers = false;
            WindowHelper.ConfigureAsSystemBar(_hWnd);

            if (_appWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.IsResizable = false;
                presenter.IsMaximizable = false;
                presenter.IsMinimizable = false;
                presenter.SetBorderAndTitleBar(false, false);
                presenter.IsAlwaysOnTop = true;
            }

            PositionAtBottomCenter();
        }

        private void PositionAtBottomCenter()
        {
            DisplayArea display = DisplayArea.GetFromWindowId(_appWindow.Id, DisplayAreaFallback.Primary);
            int widthPx = WindowHelper.ScaleToPhysicalPixels(_hWnd, WindowWidth);
            int heightPx = WindowHelper.ScaleToPhysicalPixels(_hWnd, WindowHeight);
            int x = display.WorkArea.X + (display.WorkArea.Width - widthPx) / 2;
            int y = display.WorkArea.Y + display.WorkArea.Height - heightPx - 6;

            _appWindow.MoveAndResize(new Windows.Graphics.RectInt32(x, y, widthPx, heightPx));
        }

        private void PopulateDockIcons()
        {
            var runningWindows = ShellIconHelper.GetOpenTaskbarWindows(_hWnd);
            DockIconsPanel.Children.Clear();
            _targetScales.Clear();
            _currentScales.Clear();

            foreach (var app in runningWindows)
            {
                var container = new StackPanel
                {
                    Orientation = Orientation.Vertical,
                    Spacing = 4,
                    Width = 48,
                    Height = 56,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    // İkonların yukarı doğru büyümesi için CenterPoint alt-orta noktaya sabitlenir
                    CenterPoint = new Vector3(24f, 56f, 0f)
                };

                var img = new Image
                {
                    Width = 44,
                    Height = 44,
                    Source = app.IconSource
                };

                var activeDot = new Ellipse
                {
                    Width = 4,
                    Height = 4,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Fill = new SolidColorBrush(Colors.White),
                    Opacity = app.Handle != IntPtr.Zero ? 0.9 : 0.0
                };

                container.Children.Add(img);
                container.Children.Add(activeDot);
                ToolTipService.SetToolTip(container, app.Title);

                container.PointerPressed += (_, _) =>
                {
                    if (app.Handle != IntPtr.Zero)
                        ShellIconHelper.FocusOrRestoreWindow(app.Handle);
                    else if (!string.IsNullOrEmpty(app.ExecutablePath))
                        Process.Start(new ProcessStartInfo(app.ExecutablePath) { UseShellExecute = true });
                };

                _targetScales[container] = 1f;
                _currentScales[container] = 1f;
                DockIconsPanel.Children.Add(container);
            }
        }

        private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
        {
            double mouseX = e.GetCurrentPoint(DockIconsPanel).Position.X;

            foreach (FrameworkElement iconContainer in DockIconsPanel.Children)
            {
                var transform = iconContainer.TransformToVisual(DockIconsPanel);
                double iconCenterX = transform.TransformPoint(new Windows.Foundation.Point(0, 0)).X + (iconContainer.ActualWidth / 2);
                double distance = Math.Abs(mouseX - iconCenterX);

                if (distance < EffectRadius)
                {
                    double normalized = distance / EffectRadius;
                    double scale = 1.0 + (MaxScale - 1.0) * Math.Cos(normalized * (Math.PI / 2));
                    _targetScales[iconContainer] = (float)scale;
                }
                else
                {
                    _targetScales[iconContainer] = 1f;
                }
            }
        }

        private void OnPointerExited(object sender, PointerRoutedEventArgs e)
        {
            foreach (var key in new List<FrameworkElement>(_targetScales.Keys))
            {
                _targetScales[key] = 1f;
            }
        }

        private void OnCompositionRendering(object sender, object e)
        {
            foreach (FrameworkElement icon in DockIconsPanel.Children)
            {
                float target = _targetScales.GetValueOrDefault(icon, 1f);
                float current = _currentScales.GetValueOrDefault(icon, 1f);
                float next = current + (target - current) * 0.28f;

                if (Math.Abs(next - current) > 0.002f)
                {
                    _currentScales[icon] = next;
                    icon.Scale = new Vector3(next, next, 1f);
                }
            }
        }

        private void StartAutoHideWatcher()
        {
            _autoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _autoHideTimer.Tick += (_, _) =>
            {
                if (!_isDockVisible || _isHiddenByFullscreen || !GetCursorPos(out POINT pt)) return;

                DisplayArea display = DisplayArea.GetFromWindowId(_appWindow.Id, DisplayAreaFallback.Primary);
                int bottomEdge = display.OuterBounds.Y + display.OuterBounds.Height;
                bool nearBottom = pt.Y >= bottomEdge - 80;

                if (nearBottom && _isAutoHidden)
                {
                    _isAutoHidden = false;
                    _appWindow.Show();
                }
            };
            _autoHideTimer.Start();
        }

        public void HideForFullscreen(bool hide)
        {
            _isHiddenByFullscreen = hide;
            if (hide)
            {
                _appWindow.Hide();
            }
            else if (_isDockVisible)
            {
                _appWindow.Show();
                if (_appWindow.Presenter is OverlappedPresenter presenter)
                {
                    presenter.IsAlwaysOnTop = true;
                }
            }
        }

        private void ToggleDock_Click(object sender, RoutedEventArgs e)
        {
            if (_isDockVisible)
            {
                _appWindow.Hide();
                _isDockVisible = false;
            }
            else
            {
                _appWindow.Show();
                PositionAtBottomCenter();
                _isDockVisible = true;
            }
        }

        private void LoadSavedSettings()
        {
            using RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath);
            string savedTheme = key?.GetValue("Theme") as string ?? "Default";
            ApplyTheme(savedTheme, false);

            using RegistryKey runKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
            if (runKey?.GetValue(StartupValueName) != null)
            {
                StartupMenuItem.Text = "✓ Başlangıçta Çalıştır";
            }
        }

        private void ThemeMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is RadioMenuFlyoutItem item && item.Tag is string themeTag)
            {
                ApplyTheme(themeTag, true);
            }
        }

        private void ApplyTheme(string themeTag, bool saveToRegistry)
        {
            ElementTheme targetTheme = themeTag switch
            {
                "Light" => ElementTheme.Light,
                "Dark" => ElementTheme.Dark,
                _ => ElementTheme.Default
            };

            DockRootGrid.RequestedTheme = targetTheme;
            foreach (var flyoutItem in TrayContextFlyout.Items)
            {
                flyoutItem.RequestedTheme = targetTheme;
            }

            ThemeDefaultItem.IsChecked = (targetTheme == ElementTheme.Default);
            ThemeLightItem.IsChecked = (targetTheme == ElementTheme.Light);
            ThemeDarkItem.IsChecked = (targetTheme == ElementTheme.Dark);

            if (saveToRegistry)
            {
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath);
                key?.SetValue("Theme", themeTag);
            }
        }

        private void ToggleStartup_Click(object sender, RoutedEventArgs e)
        {
            const string runKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            string exePath = Environment.ProcessPath;

            using RegistryKey key = Registry.CurrentUser.OpenSubKey(runKeyPath, true);
            if (key == null || string.IsNullOrEmpty(exePath)) return;

            if (key.GetValue(StartupValueName) == null)
            {
                key.SetValue(StartupValueName, $"\"{exePath}\"");
                StartupMenuItem.Text = "✓ Başlangıçta Çalıştır";
            }
            else
            {
                key.DeleteValue(StartupValueName, false);
                StartupMenuItem.Text = "Başlangıçta Çalıştır";
            }
        }

        private void ExitApp_Click(object sender, RoutedEventArgs e)
        {
            CleanupAndExit();
            Application.Current.Exit();
        }

        private void DockWindow_Closed(object sender, WindowEventArgs args)
        {
            CleanupAndExit();
        }

        public void CleanupAndExit()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            _autoHideTimer?.Stop();
            CompositionTarget.Rendering -= OnCompositionRendering;
            TrayIcon?.Dispose();
        }
    }
}