// Capture (one process-loopback stream per app) -> Signalsmith Stretch -> the default output device.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace PitchTap
{
    static class Stretch
    {
        [DllImport("ptstretch.dll", CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr pt_stretch_create(double sampleRate);
        [DllImport("ptstretch.dll", CallingConvention = CallingConvention.Cdecl)] public static extern void pt_stretch_destroy(IntPtr s);
        [DllImport("ptstretch.dll", CallingConvention = CallingConvention.Cdecl)] public static extern void pt_stretch_set_semitones(IntPtr s, float semitones);
        [DllImport("ptstretch.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern void pt_stretch_process(IntPtr s, float[] inL, float[] inR, float[] outL, float[] outR, int frames);
    }

    /// Captures one lowered app (and its child processes) into a small ring buffer.
    class Capture : IDisposable
    {
        const int Capacity = Wasapi.Rate, Prime = Wasapi.Rate * 10 / 1000, Target = Wasapi.Rate * 20 / 1000, TooMuch = Wasapi.Rate * 60 / 1000;
        readonly float[] ring = new float[Capacity * 2];
        readonly object gate = new object();
        int head, count;
        bool primed;
        volatile bool stop;
        public volatile bool Failed;
        public long LastSound; // Environment.TickCount of the last audible packet
        readonly Thread thread;

        public Capture(int pid)
        {
            var client = Wasapi.ProcessLoopback(pid);
            var ready = new AutoResetEvent(false);
            Marshal.ThrowExceptionForHR(client.Initialize(0, Wasapi.Loopback | Wasapi.EventCallback | Wasapi.AutoConvert,
                2000000, 0, Wasapi.FloatFormat, IntPtr.Zero));
            client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle());
            Guid iid = typeof(IAudioCaptureClient).GUID; object service;
            client.GetService(ref iid, out service);
            var capture = (IAudioCaptureClient)service;
            Marshal.ThrowExceptionForHR(client.Start());
            thread = new Thread(delegate () { Run(client, capture, ready); });
            thread.IsBackground = true; thread.Priority = ThreadPriority.Highest;
            thread.Start();
        }

        void Run(IAudioClient client, IAudioCaptureClient capture, AutoResetEvent ready)
        {
            var buffer = new float[Capacity * 2];
            while (!stop)
            {
                ready.WaitOne(100);
                int size;
                while (!stop)
                {
                    if (capture.GetNextPacketSize(out size) != 0) { Failed = true; return; }
                    if (size == 0) break;
                    IntPtr data; int frames, flags;
                    if (capture.GetBuffer(out data, out frames, out flags, IntPtr.Zero, IntPtr.Zero) != 0) { Failed = true; return; }
                    int n = Math.Min(frames, Capacity) * 2;
                    float peak = 0;
                    if ((flags & 2) == 0)
                    {
                        Marshal.Copy(data, buffer, 0, n);
                        for (int i = 0; i < n; i++)
                        {
                            buffer[i] *= Session.Gain;
                            peak = Math.Max(peak, Math.Abs(buffer[i]));
                        }
                    }
                    else Array.Clear(buffer, 0, n);
                    capture.ReleaseBuffer(frames);
                    // Hearing safety: audio that was NOT turned down would come out 100 dB too loud here. Real
                    // audio from a lowered app never gets far past full scale, so drop anything that does.
                    if (peak > 2f) { Array.Clear(buffer, 0, n); peak = 0; }
                    if (peak > 0.001f) Interlocked.Exchange(ref LastSound, Environment.TickCount);
                    Write(buffer, n / 2);
                }
            }
            client.Stop();
        }

        void Write(float[] source, int frames)
        {
            lock (gate)
            {
                for (int i = 0; i < frames; i++)
                {
                    if (count == Capacity) { head = (head + 1) % Capacity; count--; }
                    int at = (head + count) % Capacity;
                    ring[at * 2] = source[i * 2]; ring[at * 2 + 1] = source[i * 2 + 1];
                    count++;
                }
            }
        }

        /// Adds up to `frames` buffered frames to the planar mix; waits for a small cushion before starting.
        public void MixInto(float[] left, float[] right, int frames)
        {
            lock (gate)
            {
                if (count > TooMuch) { head = (head + count - Target) % Capacity; count = Target; } // drifted: catch up
                if (!primed && count < Math.Max(Prime, frames)) return;
                primed = true;
                int n = Math.Min(frames, count);
                for (int i = 0; i < n; i++)
                {
                    left[i] += ring[head * 2]; right[i] += ring[head * 2 + 1];
                    head = (head + 1) % Capacity;
                }
                count -= n;
                if (n < frames) primed = false;
            }
        }

        public void Dispose() { stop = true; thread.Join(500); }
    }

    /// Some audio drivers boost or equalise every stream (PC "audio enhancements"). Captured app audio already
    /// has that applied and PitchTap's copy would get it a second time, so measure it once per device: play an
    /// inaudibly faint 1 kHz tone and compare what comes out of PitchTap's own loopback.
    static class StreamEffects
    {
        const float Amplitude = 0.0002f; // -74 dB
        static readonly Dictionary<string, float> known = new Dictionary<string, float>();

        public static float Gain(string deviceId, IAudioClient client, IAudioRenderClient render, AutoResetEvent ready, int size)
        {
            float gain;
            if (known.TryGetValue(deviceId, out gain)) return gain;

            object o; Guid volumeId = typeof(ISimpleAudioVolume).GUID;
            client.GetService(ref volumeId, out o);
            float volume; ((ISimpleAudioVolume)o).GetMasterVolume(out volume); // the user's Volume Mixer slider

            var loop = Wasapi.ProcessLoopback(Process.GetCurrentProcess().Id);
            var captured = new AutoResetEvent(false);
            Marshal.ThrowExceptionForHR(loop.Initialize(0, Wasapi.Loopback | Wasapi.EventCallback | Wasapi.AutoConvert,
                2000000, 0, Wasapi.FloatFormat, IntPtr.Zero));
            loop.SetEventHandle(captured.SafeWaitHandle.DangerousGetHandle());
            Guid captureId = typeof(IAudioCaptureClient).GUID;
            loop.GetService(ref captureId, out o);
            var capture = (IAudioCaptureClient)o;
            Marshal.ThrowExceptionForHR(loop.Start());

            var samples = new List<float>();
            var tone = new float[size * 2];
            long t = 0;
            var clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < 500)
            {
                ready.WaitOne(20);
                int padding; client.GetCurrentPadding(out padding);
                int frames = size - padding;
                IntPtr data;
                if (frames > 0 && render.GetBuffer(frames, out data) == 0)
                {
                    for (int i = 0; i < frames; i++, t++)
                        tone[i * 2] = tone[i * 2 + 1] = (float)(Amplitude * Math.Sin(2 * Math.PI * 1000 * t / Wasapi.Rate));
                    Marshal.Copy(tone, 0, data, frames * 2);
                    render.ReleaseBuffer(frames, 0);
                }
                int packet;
                for (capture.GetNextPacketSize(out packet); packet > 0; capture.GetNextPacketSize(out packet))
                {
                    int n, flags;
                    if (capture.GetBuffer(out data, out n, out flags, IntPtr.Zero, IntPtr.Zero) != 0) break;
                    var buffer = new float[n * 2];
                    if ((flags & 2) == 0) Marshal.Copy(data, buffer, 0, buffer.Length);
                    for (int i = 0; i < n; i++) samples.Add(buffer[i * 2]);
                    capture.ReleaseBuffer(n);
                }
            }
            loop.Stop();

            // The last 0.2 s, when the tone is fully flowing.
            int length = Wasapi.Rate / 5, from = samples.Count - length;
            if (from < 0 || volume <= 0.01f) return 1;
            double re = 0, im = 0;
            for (int i = 0; i < length; i++)
            {
                double a = 2 * Math.PI * 1000 * i / Wasapi.Rate;
                re += samples[from + i] * Math.Cos(a); im += samples[from + i] * Math.Sin(a);
            }
            gain = (float)(2 * Math.Sqrt(re * re + im * im) / length / (Amplitude * volume));
            if (gain < 0.25f || gain > 4f) return 1; // muted or something odd: leave the audio alone
            return known[deviceId] = gain;
        }
    }

    /// Mixes the captures, shifts them and plays the result on the default output.
    class Player : IDisposable
    {
        volatile bool stop;
        public volatile bool Failed;
        public float Semitones;
        public readonly string DeviceId, DeviceName;
        Capture[] sources = new Capture[0];
        readonly Thread thread;

        public Player()
        {
            var device = Wasapi.DefaultOutput();
            device.GetId(out DeviceId);
            DeviceName = Wasapi.Name(device);
            var client = Wasapi.Endpoint(device);
            var ready = new AutoResetEvent(false);
            Marshal.ThrowExceptionForHR(client.Initialize(0, Wasapi.EventCallback | Wasapi.AutoConvert, 200000, 0,
                Wasapi.FloatFormat, IntPtr.Zero));
            client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle());
            Guid iid = typeof(IAudioRenderClient).GUID; object service;
            client.GetService(ref iid, out service);
            var render = (IAudioRenderClient)service;
            int size;
            Marshal.ThrowExceptionForHR(client.GetBufferSize(out size));
            Marshal.ThrowExceptionForHR(client.Start());
            float boost = StreamEffects.Gain(DeviceId, client, render, ready, size);
            thread = new Thread(delegate () { Run(client, render, ready, size, 1 / boost); });
            thread.IsBackground = true; thread.Priority = ThreadPriority.Highest;
            thread.Start();
        }

        public void SetSources(Capture[] captures) { Volatile.Write(ref sources, captures); }

        void Run(IAudioClient client, IAudioRenderClient render, AutoResetEvent ready, int size, float level)
        {
            IntPtr stretch = Stretch.pt_stretch_create(Wasapi.Rate);
            float[] inL = new float[size], inR = new float[size], outL = new float[size], outR = new float[size];
            var interleaved = new float[size * 2];
            try
            {
                while (!stop)
                {
                    ready.WaitOne(100);
                    int padding;
                    if (client.GetCurrentPadding(out padding) != 0) { Failed = true; return; }
                    int frames = size - padding;
                    if (frames <= 0) continue;
                    Array.Clear(inL, 0, frames); Array.Clear(inR, 0, frames);
                    foreach (var c in Volatile.Read(ref sources)) c.MixInto(inL, inR, frames);
                    Stretch.pt_stretch_set_semitones(stretch, Volatile.Read(ref Semitones));
                    Stretch.pt_stretch_process(stretch, inL, inR, outL, outR, frames);
                    for (int i = 0; i < frames; i++)
                    {
                        interleaved[i * 2] = Math.Max(-1f, Math.Min(1f, outL[i] * level));
                        interleaved[i * 2 + 1] = Math.Max(-1f, Math.Min(1f, outR[i] * level));
                    }
                    IntPtr data;
                    if (render.GetBuffer(frames, out data) != 0) { Failed = true; return; }
                    Marshal.Copy(interleaved, 0, data, frames * 2);
                    render.ReleaseBuffer(frames, 0);
                }
                client.Stop();
            }
            finally { Stretch.pt_stretch_destroy(stretch); }
        }

        public void Dispose() { stop = true; thread.Join(500); }
    }

    enum State { Off, Waiting, Active, Silent, Failed }

    class Status
    {
        public State State;
        public string Text;
    }

    class AudioApp
    {
        public string Exe, Name, Path;
        public bool Playing;
    }

    /// Owns the control loop: follows apps and sessions as they come and go. All settings are thread-safe.
    class Engine
    {
        volatile bool enabled, quitting;
        volatile string source = ""; // process name; "" = all system audio
        float semitones;
        readonly Thread thread;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Dictionary<int, Capture> captures = new Dictionary<int, Capture>();
        readonly HashSet<int> refused = new HashSet<int>(); // apps that couldn't be captured
        Player player;
        public volatile Status Current = new Status { State = State.Off, Text = "Off — audio plays normally" };

        public Engine()
        {
            thread = new Thread(Run);
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        public void SetEnabled(bool on) { enabled = on; wake.Set(); }
        public void SetSource(string exe) { source = exe ?? ""; wake.Set(); }
        public void SetSemitones(float value)
        {
            Volatile.Write(ref semitones, value);
            var p = player;
            if (p != null) Volatile.Write(ref p.Semitones, value);
        }

        public void Shutdown() { quitting = true; wake.Set(); thread.Join(4000); }

        void Run()
        {
            Session.RestoreAll(); // clean up after a crash or power cut
            bool running = false;
            while (!quitting)
            {
                try
                {
                    if (enabled) { Tick(); running = true; }
                    else if (running) { Stop(); running = false; }
                }
                catch (Exception e)
                {
                    Stop(); running = false;
                    Current = new Status { State = State.Failed, Text = "Audio error: " + e.Message };
                    wake.WaitOne(1000);
                }
                if (!enabled) Current = new Status { State = State.Off, Text = "Off — audio plays normally" };
                wake.WaitOne(enabled ? 100 : 500);
            }
            Stop();
        }

        void Stop()
        {
            if (player != null) { player.Dispose(); player = null; }
            foreach (var c in captures.Values) c.Dispose();
            captures.Clear();
            refused.Clear();
            Session.RestoreAll();
        }

        void Tick()
        {
            string wanted = source;
            int self = Process.GetCurrentProcess().Id;
            var matching = new List<Session>();
            foreach (var s in Session.All())
            {
                string name = Processes.Name(s.Pid);
                bool match = s.Pid != self && name != null && !name.Equals("PitchTap", StringComparison.OrdinalIgnoreCase)
                    && (wanted == "" || name.Equals(wanted, StringComparison.OrdinalIgnoreCase));
                if (match) { if (!refused.Contains(s.Pid) && !s.IsLowered) s.Set(Session.Lowered); matching.Add(s); }
                else if (s.IsLowered) s.Set(1f); // the source changed
            }

            if (player != null)
            {
                string id; Wasapi.DefaultOutput().GetId(out id);
                if (player.Failed || id != player.DeviceId) { player.Dispose(); player = null; }
            }
            if (player == null)
            {
                player = new Player();
                Volatile.Write(ref player.Semitones, Volatile.Read(ref semitones));
            }

            var roots = Processes.Roots(matching);
            var gone = new List<int>();
            foreach (var pair in captures)
                if (!roots.Contains(pair.Key) || pair.Value.Failed) gone.Add(pair.Key);
            foreach (var pid in gone) { captures[pid].Dispose(); captures.Remove(pid); }
            foreach (var pid in roots)
            {
                if (captures.ContainsKey(pid) || refused.Contains(pid)) continue;
                try { captures[pid] = new Capture(pid); }
                catch (Exception) { refused.Add(pid); } // left audible below, the other apps keep working
            }
            foreach (var s in matching) if (refused.Contains(s.Pid)) s.Set(1f);
            var all = new Capture[captures.Count];
            captures.Values.CopyTo(all, 0);
            player.SetSources(all);

            string label = wanted == "" ? "All system audio" : Processes.Friendly(wanted);
            bool heard = false;
            foreach (var c in all)
                if (c.LastSound != 0 && Environment.TickCount - Interlocked.Read(ref c.LastSound) < 3000) heard = true;
            if (all.Length == 0)
                Current = new Status { State = State.Waiting, Text = "Waiting for " + (wanted == "" ? "an app" : label) + " to play audio…" };
            else if (heard)
                Current = new Status { State = State.Active, Text = "Shifting " + label + " → " + player.DeviceName };
            else
                Current = new Status { State = State.Silent, Text = "Nothing playing from " + label + " right now" };
        }

        /// Apps that have an audio session right now.
        public static List<AudioApp> Apps()
        {
            var apps = new Dictionary<string, AudioApp>(StringComparer.OrdinalIgnoreCase);
            int self = Process.GetCurrentProcess().Id;
            foreach (var s in Session.All())
            {
                string exe = Processes.Name(s.Pid);
                if (s.Pid == self || exe == null || exe.Equals("PitchTap", StringComparison.OrdinalIgnoreCase)) continue;
                AudioApp app;
                if (!apps.TryGetValue(exe, out app))
                    apps[exe] = app = new AudioApp { Exe = exe, Name = Processes.Friendly(exe), Path = Processes.Path(s.Pid) };
                app.Playing |= s.Active;
            }
            var list = new List<AudioApp>(apps.Values);
            list.Sort(delegate (AudioApp a, AudioApp b) { return a.Playing != b.Playing ? (a.Playing ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return list;
        }
    }
}
