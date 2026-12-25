// `PitchTap --bench out.txt [seconds]`: the Mac self-test's offline cases, then on a live tone the delay PitchTap
// adds and any dropouts over a long run.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace PitchTap
{
    static class Bench
    {
        static readonly List<string> log = new List<string>();

        public static int Run(string output, int seconds)
        {
            var thread = new Thread(delegate ()
            {
                try { Offline(); Live(seconds); }
                catch (Exception e) { log.Add(e.ToString()); }
            });
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            thread.Join();
            File.WriteAllLines(output, log);
            return 0;
        }

        static float[] Shift(float semitones, float[] input)
        {
            var s = Stretch.pt_stretch_create(Wasapi.Rate);
            Stretch.pt_stretch_set_semitones(s, semitones);
            var output = new float[input.Length];
            float[] l = new float[512], ol = new float[512], or = new float[512];
            for (int at = 0; at + 512 <= input.Length; at += 512)
            {
                Array.Copy(input, at, l, 0, 512);
                Stretch.pt_stretch_process(s, l, l, ol, or, 512);
                Array.Copy(ol, 0, output, at, 512);
            }
            Stretch.pt_stretch_destroy(s);
            return output;
        }

        static float[] Sine(int frames, int onset)
        {
            var x = new float[frames];
            for (int i = onset; i < frames; i++) x[i] = (float)(0.5 * Math.Sin(2 * Math.PI * 440 * i / Wasapi.Rate));
            return x;
        }

        static void Offline()
        {
            foreach (var semitones in new float[] { 0, 12, -5, 3.25f, -12.5f })
            {
                var y = Shift(semitones, Sine(Wasapi.Rate * 3, 0));
                double first = -1, last = -1;
                int crossings = 0;
                for (int i = Wasapi.Rate / 2 + 1; i < y.Length - 512; i++)
                {
                    if (!(y[i - 1] < 0 && y[i] >= 0)) continue;
                    double t = i - 1 + -y[i - 1] / (y[i] - y[i - 1]);
                    if (first < 0) first = t; else crossings++;
                    last = t;
                }
                log.Add(string.Format("offline {0,6} semitones: {1,7:F1} Hz (want {2,7:F1})", semitones,
                    crossings * Wasapi.Rate / (last - first), 440 * Math.Pow(2, semitones / 12.0)));
            }
            int onset = Wasapi.Rate / 2;
            var z = Shift(-3, Sine(Wasapi.Rate * 2, onset));
            for (int i = 0; i < z.Length; i++)
                if (Math.Abs(z[i]) > 0.05f) { log.Add(string.Format("delay through the shifter: {0:F0} ms", (i - onset) * 1000.0 / Wasapi.Rate)); break; }
        }

        /// A process's audio as it is played, read as it arrives.
        class Tap
        {
            readonly IAudioCaptureClient capture;
            readonly float gain;
            public Tap(int pid, float gain)
            {
                this.gain = gain;
                var client = Wasapi.ProcessLoopback(pid);
                var ready = new AutoResetEvent(false);
                Marshal.ThrowExceptionForHR(client.Initialize(0, Wasapi.Loopback | Wasapi.EventCallback | Wasapi.AutoConvert,
                    2000000, 0, Wasapi.FloatFormat, IntPtr.Zero));
                client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle());
                Guid iid = typeof(IAudioCaptureClient).GUID; object o;
                client.GetService(ref iid, out o);
                capture = (IAudioCaptureClient)o;
                Marshal.ThrowExceptionForHR(client.Start());
            }

            public void Read(List<float> into)
            {
                int packet;
                for (capture.GetNextPacketSize(out packet); packet > 0; capture.GetNextPacketSize(out packet))
                {
                    IntPtr data; int frames, flags;
                    if (capture.GetBuffer(out data, out frames, out flags, IntPtr.Zero, IntPtr.Zero) != 0) return;
                    var buffer = new float[frames * 2];
                    if ((flags & 2) == 0) Marshal.Copy(data, buffer, 0, buffer.Length);
                    for (int i = 0; i < frames; i++) into.Add(buffer[i * 2] * gain);
                    capture.ReleaseBuffer(frames);
                }
            }
        }

        static void Live(int seconds)
        {
            var tone = SelfTest.Tone();
            var engine = new Engine();
            try
            {
                Thread.Sleep(1500);
                engine.SetSource("pt-tone");
                engine.SetSemitones(-3);
                engine.SetEnabled(true);
                Thread.Sleep(2000);
                var me = Process.GetCurrentProcess();
                var input = new Tap(tone.Id, Session.Gain);
                var output = new Tap(me.Id, 1);

                // Delay: silence the tone with its Volume Mixer slider, bring it back, time it at both ends.
                ISimpleAudioVolume volume = null;
                foreach (var s in Session.All()) if (s.Pid == tone.Id) volume = (ISimpleAudioVolume)s.Volume;
                var delays = new List<double>();
                var unused = new List<float>();
                for (int run = 0; run < 7; run++)
                {
                    volume.SetMasterVolume(0, IntPtr.Zero);
                    var settle = Stopwatch.StartNew();
                    while (settle.ElapsedMilliseconds < 800) { input.Read(unused); output.Read(unused); Thread.Sleep(1); }
                    volume.SetMasterVolume(1, IntPtr.Zero);
                    var clock = Stopwatch.StartNew();
                    double heard = -1, played = -1;
                    var a = new List<float>(); var b = new List<float>();
                    while (clock.ElapsedMilliseconds < 1500 && played < 0)
                    {
                        a.Clear(); b.Clear();
                        input.Read(a); output.Read(b);
                        double now = clock.Elapsed.TotalMilliseconds;
                        if (heard < 0 && a.Exists(delegate (float v) { return Math.Abs(v) > 0.01f; })) heard = now;
                        if (heard >= 0 && b.Exists(delegate (float v) { return Math.Abs(v) > 0.01f; })) played = now;
                        Thread.Sleep(1);
                    }
                    if (played >= 0) delays.Add(played - heard);
                }
                delays.Sort();
                if (delays.Count > 0)
                    log.Add(string.Format("live delay added by PitchTap: median {0:F0} ms (range {1:F0} to {2:F0}, {3} runs)",
                        delays[delays.Count / 2], delays[0], delays[delays.Count - 1], delays.Count));

                // Dropouts: 20 ms windows that fall well below the usual level.
                var x = new List<float>(); var y = new List<float>();
                Thread.Sleep(1000);
                input.Read(unused); output.Read(unused);
                var soak = Stopwatch.StartNew();
                var cpu = me.TotalProcessorTime;
                while (soak.ElapsedMilliseconds < seconds * 1000) { input.Read(x); output.Read(y); Thread.Sleep(5); }
                me.Refresh();
                log.Add("run of " + seconds + " s, app:      " + Dropouts(x));
                log.Add("run of " + seconds + " s, PitchTap: " + Dropouts(y));
                log.Add(string.Format("cpu {0:F1}% of one core (including this measurement), memory {1} MB",
                    (me.TotalProcessorTime - cpu).TotalMilliseconds * 100 / soak.ElapsedMilliseconds, me.WorkingSet64 >> 20));
            }
            finally
            {
                engine.Shutdown();
                if (!tone.HasExited) tone.Kill();
            }
        }

        static string Dropouts(List<float> x)
        {
            const int window = Wasapi.Rate / 50;
            var levels = new List<double>();
            for (int at = 0; at + window <= x.Count; at += window)
            {
                double sum = 0;
                for (int i = 0; i < window; i++) sum += x[at + i] * x[at + i];
                levels.Add(Math.Sqrt(sum / window));
            }
            if (levels.Count == 0) return "nothing captured";
            var sorted = new List<double>(levels); sorted.Sort();
            double usual = sorted[sorted.Count / 2];
            int low = 0;
            foreach (var level in levels) if (level < usual * 0.7) low++;
            var timeline = new System.Text.StringBuilder(" | per 10 s, level/low:");
            for (int from = 0; from + 500 <= levels.Count; from += 500)
            {
                var part = levels.GetRange(from, 500); int under = part.FindAll(delegate (double v) { return v < usual * 0.7; }).Count;
                part.Sort();
                timeline.AppendFormat(" {0:F3}/{1}", part[250], under);
            }
            log.Add(timeline.ToString());
            return string.Format("{0:F1} s of audio, {1} of {2} windows below 70% of the usual level",
                (double)x.Count / Wasapi.Rate, low, levels.Count);
        }
    }
}
