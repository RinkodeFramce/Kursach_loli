using System;
using System.Runtime.InteropServices;

namespace Loli_doll.Core;

public class AudioMonitor
{
    private static AudioMonitor? _instance;
    public static AudioMonitor Instance => _instance ??= new AudioMonitor();

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        int NotImpl1();
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation
    {
        [PreserveSig]
        int GetPeakValue(out float pfPeak);
    }

    private IAudioMeterInformation? _meter;
    private DateTime _lastInitAttempt = DateTime.MinValue;
    private double _silenceDuration = 0;

    public bool IsEnabled { get; set; } = true;
    public bool IsMusicPlaying { get; private set; } = false;
    public float CurrentPeak { get; private set; } = 0f;

    public void Update(double deltaTime)
    {
        if (!IsEnabled)
        {
            IsMusicPlaying = false;
            return;
        }

        if (_meter == null)
        {
            if ((DateTime.Now - _lastInitAttempt).TotalSeconds > 5)
            {
                _lastInitAttempt = DateTime.Now;
                InitMeter();
            }
            return;
        }

        try
        {
            float peak = 0;
            int hr = _meter.GetPeakValue(out peak);
            if (hr == 0)
            {
                CurrentPeak = peak;
                if (peak > 0.02f)
                {
                    _silenceDuration = 0;
                    IsMusicPlaying = true;
                }
                else
                {
                    _silenceDuration += deltaTime;
                    if (_silenceDuration >= 2.0)
                    {
                        IsMusicPlaying = false;
                    }
                }
            }
            else
            {
                _meter = null; // Re-init on next cycle if device changed
            }
        }
        catch
        {
            _meter = null;
        }
    }

    private void InitMeter()
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            // eRender = 0, eMultimedia = 1
            int hr = enumerator.GetDefaultAudioEndpoint(0, 1, out IMMDevice speakers);
            if (hr == 0 && speakers != null)
            {
                Guid iid = typeof(IAudioMeterInformation).GUID;
                object meterObj;
                hr = speakers.Activate(ref iid, 23, IntPtr.Zero, out meterObj);
                if (hr == 0 && meterObj != null)
                {
                    _meter = (IAudioMeterInformation)meterObj;
                }
            }
        }
        catch
        {
            _meter = null;
        }
    }
}
