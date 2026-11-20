using System;
using System.Runtime.InteropServices;

namespace Loli_doll.Core;

public static class IdleDetector
{
    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    public static double GetIdleSeconds()
    {
        LASTINPUTINFO lii = new LASTINPUTINFO();
        lii.cbSize = (uint)Marshal.SizeOf(lii);
        if (GetLastInputInfo(ref lii))
        {
            uint currentTicks = (uint)Environment.TickCount;
            return (currentTicks - lii.dwTime) / 1000.0;
        }
        return 0;
    }

    public static bool IsNightTime()
    {
        int hour = DateTime.Now.Hour;
        return hour >= 23 || hour < 7;
    }
}
