using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ScrcpyLauncher.Helpers;

public static class WindowHelper
{
    private const uint WM_CLOSE = 0x0010;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>让系统标题栏使用浅色主题，与应用浅色界面一致。</summary>
    public static void ApplyLightTitleBar(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int disabled = 0;
        // 20: Windows 10 2004+；19: 更早版本
        if (DwmSetWindowAttribute(hwnd, 20, ref disabled, sizeof(int)) != 0)
        {
            DwmSetWindowAttribute(hwnd, 19, ref disabled, sizeof(int));
        }
    }

    /// <summary>向指定进程的可见顶层窗口发送 WM_CLOSE，让 scrcpy 走正常退出流程。</summary>
    public static int CloseWindowsOfProcess(int processId)
    {
        var count = 0;
        EnumWindows((hWnd, _) =>
        {
            GetWindowThreadProcessId(hWnd, out var pid);
            if (pid == processId && IsWindowVisible(hWnd))
            {
                PostMessage(hWnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                count++;
            }
            return true;
        }, IntPtr.Zero);
        return count;
    }
}
