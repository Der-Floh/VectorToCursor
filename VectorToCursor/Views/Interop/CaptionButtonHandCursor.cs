using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia.Controls;

namespace VectorToCursor.Views.Interop;

// Caption buttons are non-client areas, so Windows picks their cursor instead of Avalonia.
[SupportedOSPlatform("windows")]
internal static partial class CaptionButtonHandCursor
{
    private const uint SetCursorMessage = 0x0020;
    private const int MinimizeButton = 8;
    private const int MaximizeButton = 9;
    private const int CloseButton = 20;
    private const nint HandCursorResource = 32649;

    private static readonly Win32Properties.CustomWndProcHookCallback Hook = OnWindowMessage;
    private static readonly nint HandCursor = LoadCursor(0, HandCursorResource);

    public static void Attach(TopLevel topLevel) => Win32Properties.AddWndProcHookCallback(topLevel, Hook);

    public static void Detach(TopLevel topLevel) => Win32Properties.RemoveWndProcHookCallback(topLevel, Hook);

    private static nint OnWindowMessage(nint window, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message != SetCursorMessage || GetHitTest(lParam) is not (MinimizeButton or MaximizeButton or CloseButton))
            return 0;

        SetCursor(HandCursor);
        handled = true;
        return 1;
    }

    private static int GetHitTest(nint lParam) => (short)(lParam & 0xFFFF);

    [LibraryImport("user32.dll", EntryPoint = "LoadCursorW")]
    private static partial nint LoadCursor(nint instance, nint cursorName);

    [LibraryImport("user32.dll")]
    private static partial nint SetCursor(nint cursor);
}
