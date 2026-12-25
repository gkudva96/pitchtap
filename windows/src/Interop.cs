// Core Audio COM declarations (only the members PitchTap calls; earlier vtable slots are placeholders).
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace PitchTap
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        void GetCount(out int count);
        void Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        void Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        void OpenPropertyStore(int access, out IPropertyStore store);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        void GetCount(out int count);
        void GetAt(int index, out PropertyKey key);
        void GetValue(ref PropertyKey key, out PropVariant value);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PropertyKey { public Guid Id; public int Pid; }

    [StructLayout(LayoutKind.Sequential)]
    struct PropVariant
    {
        public short Type, R1, R2, R3;
        public IntPtr Value, Extra;
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        void GetAudioSessionControl(IntPtr a, int b, out IntPtr c);
        void GetSimpleAudioVolume(IntPtr a, int b, out IntPtr c);
        void GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        void GetCount(out int count);
        void GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        void GetDisplayName(out IntPtr s);
        void SetDisplayName(IntPtr s, IntPtr g);
        void GetIconPath(out IntPtr s);
        void SetIconPath(IntPtr s, IntPtr g);
        void GetGroupingParam(out Guid g);
        void SetGroupingParam(IntPtr a, IntPtr g);
        void RegisterAudioSessionNotification(IntPtr n);
        void UnregisterAudioSessionNotification(IntPtr n);
        void GetSessionIdentifier(out IntPtr s);
        void GetSessionInstanceIdentifier(out IntPtr s);
        [PreserveSig] int GetProcessId(out int pid);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        void SetMasterVolume(float level, IntPtr context);
        void GetMasterVolume(out float level);
    }

    [ComImport, Guid("1C158861-B533-4B30-B1CF-E853E51C59B8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IChannelAudioVolume
    {
        [PreserveSig] int GetChannelCount(out int count);
        [PreserveSig] int SetChannelVolume(int index, float level, IntPtr context);
        [PreserveSig] int GetChannelVolume(int index, out float level);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int share, uint flags, long buffer, long period, IntPtr format, IntPtr session);
        [PreserveSig] int GetBufferSize(out int frames);
        void GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out int frames);
        void IsFormatSupported(int share, IntPtr format, out IntPtr closest);
        void GetMixFormat(out IntPtr format);
        void GetDevicePeriod(out long def, out long min);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        void Reset();
        void SetEventHandle(IntPtr handle);
        void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out int frames, out int flags, IntPtr devicePosition, IntPtr qpc);
        [PreserveSig] int ReleaseBuffer(int frames);
        [PreserveSig] int GetNextPacketSize(out int frames);
    }

    [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioRenderClient
    {
        [PreserveSig] int GetBuffer(int frames, out IntPtr data);
        [PreserveSig] int ReleaseBuffer(int frames, int flags);
    }

    [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IActivateAudioInterfaceAsyncOperation
    {
        void GetActivateResult(out int result, [MarshalAs(UnmanagedType.IUnknown)] out object activated);
    }

    [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IActivateAudioInterfaceCompletionHandler
    {
        void ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation);
    }

    [ComImport, Guid("94ea2b94-e9cc-49e0-c0ff-ee64ca8f5b90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAgileObject { }

    [ComVisible(true)]
    public class ActivationHandler : IActivateAudioInterfaceCompletionHandler, IAgileObject
    {
        public readonly ManualResetEvent Done = new ManualResetEvent(false);
        void IActivateAudioInterfaceCompletionHandler.ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation) { Done.Set(); }
    }

    static class Wasapi
    {
        public const int Rate = 48000;
        public const uint Loopback = 0x00020000, EventCallback = 0x00040000, AutoConvert = 0x80000000 | 0x08000000;

        [DllImport("Mmdevapi.dll")]
        static extern int ActivateAudioInterfaceAsync([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid iid,
            IntPtr activationParams, IActivateAudioInterfaceCompletionHandler handler,
            out IActivateAudioInterfaceAsyncOperation operation);

        /// Stereo 32-bit float at 48 kHz; Windows converts to and from the device format.
        public static readonly IntPtr FloatFormat = MakeFormat();

        static IntPtr MakeFormat()
        {
            IntPtr f = Marshal.AllocHGlobal(18);
            Marshal.WriteInt16(f, 0, 3); Marshal.WriteInt16(f, 2, 2); Marshal.WriteInt32(f, 4, Rate);
            Marshal.WriteInt32(f, 8, Rate * 8); Marshal.WriteInt16(f, 12, 8); Marshal.WriteInt16(f, 14, 32);
            Marshal.WriteInt16(f, 16, 0);
            return f;
        }

        /// A capture client for one process and its children (Windows 10 2004+ / Windows 11).
        public static IAudioClient ProcessLoopback(int pid)
        {
            IntPtr blob = Marshal.AllocHGlobal(12), variant = Marshal.AllocHGlobal(24);
            try
            {
                Marshal.WriteInt32(blob, 0, 1); Marshal.WriteInt32(blob, 4, pid); Marshal.WriteInt32(blob, 8, 0);
                for (int i = 0; i < 24; i++) Marshal.WriteByte(variant, i, 0);
                Marshal.WriteInt16(variant, 0, 65); Marshal.WriteInt32(variant, 8, 12); Marshal.WriteIntPtr(variant, 16, blob);
                Guid iid = typeof(IAudioClient).GUID;
                var handler = new ActivationHandler();
                IActivateAudioInterfaceAsyncOperation operation;
                Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref iid, variant, handler, out operation));
                if (!handler.Done.WaitOne(5000)) throw new TimeoutException("Audio capture didn't start.");
                int result; object activated;
                operation.GetActivateResult(out result, out activated);
                Marshal.ThrowExceptionForHR(result);
                return (IAudioClient)activated;
            }
            finally { Marshal.FreeHGlobal(blob); Marshal.FreeHGlobal(variant); }
        }

        public static IAudioClient Endpoint(IMMDevice device)
        {
            Guid iid = typeof(IAudioClient).GUID; object o;
            device.Activate(ref iid, 23, IntPtr.Zero, out o);
            return (IAudioClient)o;
        }

        public static IMMDevice DefaultOutput()
        {
            var e = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            IMMDevice d;
            Marshal.ThrowExceptionForHR(e.GetDefaultAudioEndpoint(0, 0, out d));
            return d;
        }

        public static string Name(IMMDevice device)
        {
            IPropertyStore store;
            device.OpenPropertyStore(0, out store);
            var key = new PropertyKey { Id = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Pid = 14 };
            PropVariant value;
            store.GetValue(ref key, out value);
            string name = value.Type == 31 ? Marshal.PtrToStringUni(value.Value) : "your speakers";
            if (value.Type == 31) Marshal.FreeCoTaskMem(value.Value);
            return name;
        }
    }
}
