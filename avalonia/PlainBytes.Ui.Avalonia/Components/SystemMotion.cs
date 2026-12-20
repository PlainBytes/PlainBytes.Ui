using System.Runtime.InteropServices;

namespace PlainBytes.Ui;

/// <summary>The system's setting for reduced motion, which Avalonia doesn't pass on.</summary>
internal static class SystemMotion
{
    private const uint GetClientAreaAnimation = 0x1042;

    /// <summary>
    /// Whether the system asks for less motion: "Animation effects" is off on Windows, or "Reduce motion" is on in
    /// macOS. False elsewhere and when the system can't be asked. Both calls only read a setting.
    /// </summary>
    public static bool IsReduced
    {
        get
        {
            try
            {
                if (OperatingSystem.IsWindows()) return SystemParametersInfo(GetClientAreaAnimation, 0, out var isAnimated, 0) != 0 && isAnimated == 0;
                if (OperatingSystem.IsMacOS()) return Ask(Send(GetClass("NSWorkspace"), GetSelector("sharedWorkspace")), GetSelector("accessibilityDisplayShouldReduceMotion")) != 0;
            }
            catch (Exception)
            {
                // A spinner that moves is better than an app that stops.
            }
            return false;
        }
    }

    // A BOOL is an int on Windows and a byte on macOS. A message to a class that isn't loaded returns 0.
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int SystemParametersInfo(uint action, uint parameter, out int value, uint update);

    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_getClass")]
    private static extern IntPtr GetClass(string name);

    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "sel_registerName")]
    private static extern IntPtr GetSelector(string name);

    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr Send(IntPtr target, IntPtr selector);

    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
    private static extern byte Ask(IntPtr target, IntPtr selector);
}
