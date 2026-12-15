using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace UniDesk.Helpers;

/// <summary>
/// Applies GPU-composited DWM frosted-glass blur with native hardware rounded-corner clipping.
/// AccentFlags and GradientColor must remain 0 on Windows 11 24H2+/26H2 so DWM preserves
/// per-pixel alpha transparency instead of filling an opaque dark backing tint.
/// </summary>
public static class FrostedGlassHelper
{
    public const string SettingKey = "FrostedGlass";

    private const int WcaAccentPolicy = 19;
    private const int AccentDisabled = 0;
    private const int AccentEnableBlurBehind = 3;

    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const uint DwmpDoNotRound = 1;
    private const uint DwmpRound = 2;
    private const uint DwmwaColorNone = 0xFFFFFFFE;

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(
        IntPtr hwnd,
        ref WindowCompositionAttributeData data);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attribute,
        ref uint attributeValue,
        int attributeSize);

    public static bool IsSupported(Version osVersion) =>
        osVersion.Major >= 10 && osVersion.Build >= 22000;

    public static bool Apply(Window window, bool enable)
    {
        if (window == null || !IsSupported(Environment.OSVersion.Version))
        {
            return false;
        }

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var cornerPreference = enable ? DwmpRound : DwmpDoNotRound;
            _ = DwmSetWindowAttribute(
                handle,
                DwmwaWindowCornerPreference,
                ref cornerPreference,
                sizeof(uint));

            var borderColor = DwmwaColorNone;
            _ = DwmSetWindowAttribute(
                handle,
                DwmwaBorderColor,
                ref borderColor,
                sizeof(uint));

            var accent = new AccentPolicy
            {
                AccentState = enable ? AccentEnableBlurBehind : AccentDisabled,
                AccentFlags = 0,
                GradientColor = 0
            };

            var size = Marshal.SizeOf<AccentPolicy>();
            var accentPtr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(accent, accentPtr, fDeleteOld: false);
                var data = new WindowCompositionAttributeData
                {
                    Attribute = WcaAccentPolicy,
                    Data = accentPtr,
                    SizeOfData = size
                };
                return SetWindowCompositionAttribute(handle, ref data) != 0;
            }
            finally
            {
                Marshal.FreeHGlobal(accentPtr);
            }
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }
}
