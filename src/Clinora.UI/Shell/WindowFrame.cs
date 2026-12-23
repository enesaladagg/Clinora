using System.Runtime.InteropServices;

namespace Clinora.UI.Shell;

/// <summary>Windows 11 rounded corners and shadow for windows without a caption bar.</summary>
internal static class WindowFrame
{
    private const int CornerPreference = 33;
    private const int Round = 2;
    private const int CaptionButtonDown = 0xA1;
    private const int Caption = 2;
    private const int SetIcon = 0x80;

    public const int MinimizeBox = 0x20000;
    public const int SystemMenu = 0x80000;

#pragma warning disable SYSLIB1054 // The generated marshalling would need unsafe code in the whole project.
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(nint window, ref Margins margins);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
#pragma warning restore SYSLIB1054

    /// <summary>Moves the window with the mouse as if its caption bar had been pressed.</summary>
    public static void Drag(Form form, Control pressed)
    {
        pressed.Capture = false;
        _ = SendMessage(form.Handle, CaptionButtonDown, Caption, 0);
    }

    /// <summary>Gives the taskbar its icon when the caption bar draws a logo of its own.</summary>
    public static void ShowTaskbarIcon(Form form, Icon icon)
    {
        _ = SendMessage(form.Handle, SetIcon, 0, icon.Handle);
        _ = SendMessage(form.Handle, SetIcon, 1, icon.Handle);
    }

    /// <summary>Older Windows versions ignore the request and keep square corners.</summary>
    public static void RoundCorners(Form form)
    {
        var round = Round;
        _ = DwmSetWindowAttribute(form.Handle, CornerPreference, ref round, sizeof(int));
        var margins = new Margins { Bottom = 1 };
        _ = DwmExtendFrameIntoClientArea(form.Handle, ref margins);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }
}
