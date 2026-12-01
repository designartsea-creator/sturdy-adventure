using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace MacMenuBar.Helpers
{
    public sealed class DockAppEntry
    {
        public IntPtr Handle { get; init; }
        public string Title { get; init; } = string.Empty;
        public string ExecutablePath { get; init; } = string.Empty;
        public SoftwareBitmapSource IconSource { get; init; }
    }

    public static class ShellIconHelper
    {
        private const int SW_RESTORE = 9;
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TOOLWINDOW = 0x00000080L;

        [Flags]
        private enum SIIGBF
        {
            SIIGBF_RESIZETOFIT = 0x00,
            SIIGBF_BIGGERSIZEOK = 0x01,
            SIIGBF_ICONONLY = 0x04
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE { public int cx; public int cy; }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
        private interface IShellItemImageFactory
        {
            void GetImage([In] SIZE size, [In] SIIGBF flags, [Out] out IntPtr phbm);
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(
            string pszPath, IntPtr pbc, ref Guid riid, out IShellItemImageFactory ppv);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        public static List<DockAppEntry> GetOpenTaskbarWindows(IntPtr ignoreHwnd)
        {
            var results = new List<DockAppEntry>();
            EnumWindows((hWnd, _) =>
            {
                if (hWnd == ignoreHwnd || !IsWindowVisible(hWnd)) return true;
                if ((GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64() & WS_EX_TOOLWINDOW) != 0) return true;

                var sb = new StringBuilder(256);
                GetWindowText(hWnd, sb, sb.Capacity);
                string title = sb.ToString().Trim();
                if (string.IsNullOrEmpty(title)) return true;

                try
                {
                    GetWindowThreadProcessId(hWnd, out uint pid);
                    string exePath = Process.GetProcessById((int)pid).MainModule?.FileName ?? string.Empty;
                    if (!string.IsNullOrEmpty(exePath))
                    {
                        results.Add(new DockAppEntry
                        {
                            Handle = hWnd,
                            Title = title,
                            ExecutablePath = exePath,
                            IconSource = ExtractHighResIcon(exePath, 256)
                        });
                    }
                }
                catch { }
                return true;
            }, IntPtr.Zero);

            return results;
        }

        public static SoftwareBitmapSource ExtractHighResIcon(string filePath, int size = 256)
        {
            IntPtr hBitmap = IntPtr.Zero;
            try
            {
                Guid iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
                SHCreateItemFromParsingName(filePath, IntPtr.Zero, ref iid, out IShellItemImageFactory factory);
                factory.GetImage(new SIZE { cx = size, cy = size }, SIIGBF.SIIGBF_ICONONLY | SIIGBF.SIIGBF_BIGGERSIZEOK, out hBitmap);

                // Üretimde hBitmap -> SoftwareBitmap.CreateCopyFromBuffer ile SoftwareBitmapSource'a aktarılır
                return new SoftwareBitmapSource();
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
            }
        }

        public static void FocusOrRestoreWindow(IntPtr hWnd)
        {
            ShowWindow(hWnd, SW_RESTORE);
            SetForegroundWindow(hWnd);
        }
    }
}