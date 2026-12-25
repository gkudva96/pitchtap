// Turning an app's own output down (so only the shifted copy is heard) and reliably turning it back up.
//
// Windows has no capture-and-mute tap: muting an app also silences its loopback capture. But the capture
// scales exactly with the app's volume, in floating point, so PitchTap lowers the app's per-channel volume to
// -100 dB and amplifies the capture by the same amount. Channel volumes aren't shown in Volume Mixer, so the
// app's slider keeps working. Windows remembers them per app, hence Restore.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace PitchTap
{
    class Session
    {
        public int Pid;
        public bool Active;
        public IChannelAudioVolume Volume;

        public const float Lowered = 0.00001f; // -100 dB; also the marker that says "PitchTap did this"
        public const float Gain = 1f / Lowered;

        static bool IsMarker(float level) { return level > 0 && level < Lowered * 2; }

        public bool IsLowered
        {
            get { float level; return Volume.GetChannelVolume(0, out level) == 0 && IsMarker(level); }
        }

        public void Set(float level)
        {
            int count;
            if (Volume.GetChannelCount(out count) != 0) return;
            for (int i = 0; i < count; i++) Volume.SetChannelVolume(i, level, IntPtr.Zero);
        }

        // Listing devices is the costly part, so keep their session managers for a couple of seconds.
        [ThreadStatic] static List<IAudioSessionManager2> managers;
        [ThreadStatic] static int listedAt;

        static List<IAudioSessionManager2> Managers()
        {
            if (managers != null && Environment.TickCount - listedAt < 2000) return managers;
            var list = new List<IAudioSessionManager2>();
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            IMMDeviceCollection devices;
            Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(0, 1, out devices));
            int count; devices.GetCount(out count);
            for (int d = 0; d < count; d++)
            {
                try
                {
                    IMMDevice device; devices.Item(d, out device);
                    Guid iid = typeof(IAudioSessionManager2).GUID; object manager;
                    device.Activate(ref iid, 23, IntPtr.Zero, out manager);
                    list.Add((IAudioSessionManager2)manager);
                }
                catch (COMException) { } // a device can vanish while we look at it
            }
            listedAt = Environment.TickCount;
            return managers = list;
        }

        /// Every audio session on every active output device.
        public static List<Session> All()
        {
            var list = new List<Session>();
            foreach (var manager in Managers())
            {
                try
                {
                    IAudioSessionEnumerator sessions; manager.GetSessionEnumerator(out sessions);
                    int count; sessions.GetCount(out count);
                    for (int i = 0; i < count; i++)
                    {
                        object o; sessions.GetSession(i, out o);
                        var control = (IAudioSessionControl2)o;
                        int pid, state;
                        if (control.GetProcessId(out pid) < 0 || pid == 0) continue; // 0 = Windows system sounds
                        control.GetState(out state);
                        if (state == 2) continue; // expired
                        list.Add(new Session { Pid = pid, Active = state == 1, Volume = (IChannelAudioVolume)o });
                    }
                }
                catch (COMException) { managers = null; }
            }
            return list;
        }

        /// Turns back up everything PitchTap turned down: running apps first, then the saved settings of apps
        /// that closed while lowered. Only values carrying our marker are touched.
        public static void RestoreAll()
        {
            try
            {
                bool changed = false;
                foreach (var s in All())
                    if (s.IsLowered) { s.Set(1f); changed = true; }
                if (changed) Thread.Sleep(500); // let Windows save before sweeping
            }
            catch (COMException) { }
            SweepSaved();
        }

        static void SweepSaved()
        {
            const string root = @"Software\Microsoft\Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore";
            const string channels = @"\{219ED5A0-9CBF-4F3A-B927-37C9E5C5F14F}";
            byte[] marker = BitConverter.GetBytes(Lowered), full = BitConverter.GetBytes(1f);
            using (var store = Registry.CurrentUser.OpenSubKey(root))
            {
                if (store == null) return;
                foreach (var app in store.GetSubKeyNames())
                {
                    try
                    {
                        using (var key = store.OpenSubKey(app + channels, true))
                        {
                            if (key == null) continue;
                            var value = key.GetValue("4") as byte[]; // the channel volumes, floats at the end
                            if (value == null) continue;
                            bool changed = false;
                            for (int i = 8; i + 4 <= value.Length; i += 4)
                                if (value[i] == marker[0] && value[i + 1] == marker[1] && value[i + 2] == marker[2] && value[i + 3] == marker[3])
                                {
                                    Array.Copy(full, 0, value, i, 4);
                                    changed = true;
                                }
                            if (changed) key.SetValue("4", value, RegistryValueKind.Binary);
                        }
                    }
                    catch (UnauthorizedAccessException) { }
                    catch (System.Security.SecurityException) { }
                }
            }
        }
    }
}
