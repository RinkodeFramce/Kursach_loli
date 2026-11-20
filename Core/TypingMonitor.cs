using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Loli_doll.Core;

public class TypingMonitor
{
    private static TypingMonitor? _instance;
    public static TypingMonitor Instance => _instance ??= new TypingMonitor();

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private readonly List<DateTime> _keyPresses = new();
    public bool IsEnabled { get; set; } = true;
    public bool IsTypingFast { get; private set; } = false;

    public void Update()
    {
        if (!IsEnabled)
        {
            IsTypingFast = false;
            return;
        }

        // Check common typing keys: A-Z, 0-9, Space, Enter, Backspace
        bool anyPressed = false;
        for (int k = 0x41; k <= 0x5A; k++) // A-Z
        {
            if ((GetAsyncKeyState(k) & 1) != 0) { anyPressed = true; break; }
        }
        if (!anyPressed)
        {
            for (int k = 0x30; k <= 0x39; k++) // 0-9
            {
                if ((GetAsyncKeyState(k) & 1) != 0) { anyPressed = true; break; }
            }
        }
        if (!anyPressed)
        {
            if ((GetAsyncKeyState(0x20) & 1) != 0 || // Space
                (GetAsyncKeyState(0x0D) & 1) != 0 || // Enter
                (GetAsyncKeyState(0x08) & 1) != 0)   // Backspace
            {
                anyPressed = true;
            }
        }

        DateTime now = DateTime.UtcNow;
        if (anyPressed)
        {
            _keyPresses.Add(now);
        }

        // Keep last 3 seconds
        _keyPresses.RemoveAll(t => (now - t).TotalSeconds > 3.0);

        // Fast typing threshold: >= 12 keypresses in 3 seconds (~240 CPM)
        IsTypingFast = (_keyPresses.Count >= 12);
    }
}
