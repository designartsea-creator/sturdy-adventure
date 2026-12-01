using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace NovaDock.Wpf
{
    public partial class DockWindow : Window
    {
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWM_BACKDROP_VALUE = 3; // 1=None, 2=Mica, 3=Acrylic

        public DockWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;

            // Ekranın alt ortasına yerleştir (üst Finder çubuğu olmadan yüzen Dock)
            Rect workArea = SystemParameters.WorkArea;
            this.Left = workArea.Left + (workArea.Width - this.Width) / 2.0;
            this.Top = workArea.Bottom - this.Height - 10;

            // DWM Acrylic / Mica Backdrop Uygula
            int backdropType = DWM_BACKDROP_VALUE;
            DwmSetWindowAttribute(hWnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));

            // Alt+Tab ve Win+Tab'dan gizle, odak çalmayı engelle
            const int GWL_EXSTYLE = -20;
            const int WS_EX_TOOLWINDOW = 0x00000080;
            const int WS_EX_NOACTIVATE = 0x08000000;
            int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
            SetWindowLong(hWnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    }
}