using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Screen = System.Windows.Forms.Screen;

namespace BigPictureAutoAudioSwitch.Helpers;

public static class WindowSizing
{
    /// <summary>
    /// Keeps a window that sizes itself to its content within the work area of the monitor it is on:
    /// caps its height (so the content scrolls instead of running off screen) and moves it up
    /// when content that appears later would push its bottom edge below the taskbar.
    /// </summary>
    public static void KeepInWorkArea(this Window window)
    {
        window.SourceInitialized += (_, _) => LimitHeight(window);
        window.LocationChanged += (_, _) => LimitHeight(window);
        window.DpiChanged += (_, _) => LimitHeight(window);
        window.SizeChanged += (_, _) => MoveIntoView(window);
    }

    private static void LimitHeight(Window window)
    {
        if (GetWorkArea(window) is { } workArea)
        {
            window.MaxHeight = workArea.Height;
        }
    }

    private static void MoveIntoView(Window window)
    {
        // Before the window is loaded, WindowStartupLocation still decides its position
        if (!window.IsLoaded || GetWorkArea(window) is not { } workArea) return;

        if (window.Top + window.ActualHeight > workArea.Bottom)
        {
            window.Top = Math.Max(workArea.Top, workArea.Bottom - window.ActualHeight);
        }
    }

    /// <summary>
    /// Gets the work area of the window's monitor in device-independent units.
    /// </summary>
    private static Rect? GetWorkArea(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return null;

        var area = Screen.FromHandle(handle).WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(window);
        return new Rect(
            area.X / dpi.DpiScaleX,
            area.Y / dpi.DpiScaleY,
            area.Width / dpi.DpiScaleX,
            area.Height / dpi.DpiScaleY);
    }
}
