#include <windows.h>
#include <dwmapi.h>

#pragma comment(lib, "dwmapi.lib")

#ifndef DWMWA_WINDOW_CORNER_PREFERENCE
#define DWMWA_WINDOW_CORNER_PREFERENCE 33
#endif
#ifndef DWMWA_SYSTEMBACKDROP_TYPE
#define DWMWA_SYSTEMBACKDROP_TYPE 38
#endif

constexpr int DOCK_WIDTH = 520;
constexpr int DOCK_HEIGHT = 72;
HWND g_hDockWnd = nullptr;

// DWM Yuvarlatılmış Köşe ve Acrylic / Mica Efekti Uygulama
void ApplyLiquidGlass(HWND hWnd)
{
    int cornerPref = 2; // DWMWCP_ROUND
    DwmSetWindowAttribute(hWnd, DWMWA_WINDOW_CORNER_PREFERENCE, &cornerPref, sizeof(cornerPref));

    int backdropType = 3; // 1=Auto/None, 2=Mica, 3=Acrylic
    DwmSetWindowAttribute(hWnd, DWMWA_SYSTEMBACKDROP_TYPE, &backdropType, sizeof(backdropType));
}

LRESULT CALLBACK WndProc(HWND hWnd, UINT msg, WPARAM wParam, LPARAM lParam)
{
    if (msg == WM_DESTROY)
    {
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcW(hWnd, msg, wParam, lParam);
}

int WINAPI wWinMain(HINSTANCE hInstance, HINSTANCE, PWSTR, int nCmdShow)
{
    const wchar_t CLASS_NAME[] = L"NovaDockFloatingClass";

    WNDCLASSEXW wc = {};
    wc.cbSize = sizeof(WNDCLASSEXW);
    wc.lpfnWndProc = WndProc;
    wc.hInstance = hInstance;
    wc.lpszClassName = CLASS_NAME;
    RegisterClassExW(&wc);

    DWORD exStyle = WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
    RECT workArea = {};
    SystemParametersInfoW(SPI_GETWORKAREA, 0, &workArea, 0);

    int x = workArea.left + ((workArea.right - workArea.left) - DOCK_WIDTH) / 2;
    int y = workArea.bottom - DOCK_HEIGHT - 12;

    g_hDockWnd = CreateWindowExW(
        exStyle,
        CLASS_NAME,
        L"Nova Dock",
        WS_POPUP | WS_VISIBLE,
        x, y, DOCK_WIDTH, DOCK_HEIGHT,
        nullptr, nullptr, hInstance, nullptr
    );

    ApplyLiquidGlass(g_hDockWnd);
    ShowWindow(g_hDockWnd, nCmdShow);

    MSG msg = {};
    while (GetMessageW(&msg, nullptr, 0, 0))
    {
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }
    return 0;
}