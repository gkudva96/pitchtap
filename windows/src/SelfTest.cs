// Offline DSP checks, then a live end-to-end run against a tone played by a second process.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace PitchTap
{
    static class SelfTest
    {
        static readonly List<string> log = new List<string>();
        static bool passed = true;

        static void Check(bool ok, string text)
        {
            passed &= ok;
            log.Add((ok ? "PASS  " : "FAIL  ") + text);
        }

        public static int Run(string output)
        {
            var thread = new Thread(delegate ()
            {
                try { Offline(); Live(); }
                catch (Exception e) { Check(false, e.ToString()); }
            });
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            thread.Join();
            log.Add(passed ? "All checks passed." : "Self-test FAILED.");
            File.WriteAllLines(output, log);
            return passed ? 0 : 1;
        }

        /// Shifts a real app that is already playing a 440 Hz tone up an octave and reports what the speakers get.
        public static void Probe(string output, string exe)
        {
            var thread = new Thread(delegate ()
            {
                var engine = new Engine();
                Action<string> report = delegate (string label)
                {
                    var x = Speakers(2000);
                    double at440 = 0, at880 = 0;
                    int window = Wasapi.Rate / 10, n = 0;
                    for (int at = window; at + window <= x.Count; at += window, n++)
                    { at440 += Level(x, at, window, 440); at880 += Level(x, at, window, 880); }
                    log.Add(string.Format("{0,-10} 440 Hz {1:F5}   880 Hz {2:F5}   {3}", label, at440 / n, at880 / n, engine.Current.Text));
                };
                try
                {
                    report("off");
                    engine.SetSource(exe == "*" ? "" : exe); engine.SetSemitones(12); engine.SetEnabled(true); // "*" = all system audio
                    Thread.Sleep(2000);
                    report("on +12");
                    var me = Process.GetCurrentProcess();
                    var cpu = me.TotalProcessorTime; var clock = Stopwatch.StartNew();
                    var before = new Dictionary<int, double>();
                    foreach (ProcessThread t in me.Threads) before[t.Id] = t.TotalProcessorTime.TotalMilliseconds;
                    Thread.Sleep(20000);
                    me.Refresh();
                    foreach (ProcessThread t in me.Threads)
                    {
                        double was; before.TryGetValue(t.Id, out was);
                        double used = (t.TotalProcessorTime.TotalMilliseconds - was) * 100 / clock.ElapsedMilliseconds;
                        if (used > 0.5) log.Add(string.Format("thread {0} priority {1}: {2:F1}%", t.Id, t.CurrentPriority, used));
                    }
                    log.Add(string.Format("cpu {0:F1}% of one core, memory {1} MB, after 20 s",
                        (me.TotalProcessorTime - cpu).TotalMilliseconds * 100 / clock.ElapsedMilliseconds, me.WorkingSet64 >> 20));
                    engine.SetSemitones(0);
                    Thread.Sleep(1000);
                    report("on 0");
                    engine.SetEnabled(false);
                    Thread.Sleep(2000);
                    report("off again");
                }
                catch (Exception e) { log.Add(e.ToString()); }
                finally { engine.Shutdown(); }
                log.Add(Levels(exe));
            });
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            thread.Join();
            File.WriteAllLines(output, log);
        }

        /// The channel volume of each of an app's audio sessions (1 = untouched).
        public static string Levels(string exe)
        {
            var parts = new List<string>();
            foreach (var s in Session.All())
                if (string.Equals(Processes.Name(s.Pid), exe, StringComparison.OrdinalIgnoreCase))
                { float level; s.Volume.GetChannelVolume(0, out level); parts.Add(level.ToString()); }
            return exe + " channel volumes: " + string.Join(", ", parts);
        }

        /// Amplitude of one frequency in the signal.
        static double Level(IList<float> x, int from, int length, double hz)
        {
            double re = 0, im = 0;
            for (int i = 0; i < length; i++)
            {
                double a = 2 * Math.PI * hz * i / Wasapi.Rate;
                re += x[from + i] * Math.Cos(a); im += x[from + i] * Math.Sin(a);
            }
            return 2 * Math.Sqrt(re * re + im * im) / length;
        }

        static void Offline()
        {
            foreach (int semitones in new[] { -12, -1, 7, 12 })
            {
                var s = Stretch.pt_stretch_create(Wasapi.Rate);
                Stretch.pt_stretch_set_semitones(s, semitones);
                var output = new List<float>();
                float[] l = new float[480], r = new float[480], ol = new float[480], or = new float[480];
                var cpu = Stopwatch.StartNew();
                for (int block = 0; block < 200; block++)
                {
                    for (int i = 0; i < 480; i++) l[i] = r[i] = (float)(0.3 * Math.Sin(2 * Math.PI * 440 * (block * 480 + i) / Wasapi.Rate));
                    Stretch.pt_stretch_process(s, l, r, ol, or, 480);
                    output.AddRange(ol);
                }
                log.Add(string.Format("      pitch shifter cost: {0:F1}% of one core", cpu.ElapsedMilliseconds / 20.0));
                Stretch.pt_stretch_destroy(s);
                double want = 440 * Math.Pow(2, semitones / 12.0);
                double level = Level(output, Wasapi.Rate, Wasapi.Rate / 2, want);
                Check(level > 0.2, string.Format("offline {0,3} semitones: {1:F1} Hz at level {2:F3} (input 0.300)", semitones, want, level));
            }
        }

        /// Records what reaches the default output device.
        static List<float> Speakers(int ms) { return Record(Wasapi.Endpoint(Wasapi.DefaultOutput()), ms); }

        static List<float> Record(IAudioClient client, int ms)
        {
            Marshal.ThrowExceptionForHR(client.Initialize(0, Wasapi.Loopback | Wasapi.AutoConvert, 5000000, 0, Wasapi.FloatFormat, IntPtr.Zero));
            Guid iid = typeof(IAudioCaptureClient).GUID; object o;
            client.GetService(ref iid, out o);
            var capture = (IAudioCaptureClient)o;
            var samples = new List<float>();
            client.Start();
            var clock = Stopwatch.StartNew();
            while (clock.ElapsedMilliseconds < ms)
            {
                Thread.Sleep(10);
                int size;
                for (capture.GetNextPacketSize(out size); size > 0; capture.GetNextPacketSize(out size))
                {
                    IntPtr data; int frames, flags;
                    capture.GetBuffer(out data, out frames, out flags, IntPtr.Zero, IntPtr.Zero);
                    var buffer = new float[frames * 2];
                    if ((flags & 2) == 0) Marshal.Copy(data, buffer, 0, buffer.Length);
                    for (int i = 0; i < frames; i++) samples.Add(buffer[i * 2]);
                    capture.ReleaseBuffer(frames);
                }
            }
            client.Stop();
            return samples;
        }

        /// Levels at 1 kHz (the tone) and 2 kHz (the tone an octave up), worst case over short windows.
        static void Measure(out double original, out double shifted, out double steadiest)
        {
            var x = Speakers(2000);
            int window = Wasapi.Rate / 10;
            original = 0; shifted = 0; steadiest = double.MaxValue;
            for (int at = window; at + window <= x.Count; at += window)
            {
                original = Math.Max(original, Level(x, at, window, 1000));
                double up = Level(x, at, window, 2000);
                shifted += up;
                steadiest = Math.Min(steadiest, up);
            }
            shifted /= Math.Max(1, x.Count / window - 1);
        }

        public static Process Tone()
        {
            // A copy under another name, so the engine treats it as someone else's app.
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string copy = Path.Combine(Path.GetDirectoryName(exe), "pt-tone.exe");
            File.Copy(exe, copy, true);
            return Process.Start(new ProcessStartInfo(copy, "--tone") { UseShellExecute = false });
        }

        static float ChannelLevel(int pid)
        {
            foreach (var s in Session.All())
                if (s.Pid == pid) { float level; s.Volume.GetChannelVolume(0, out level); return level; }
            return -1;
        }

        static void Live()
        {
            var tone = Tone();
            var engine = new Engine();
            try
            {
                Thread.Sleep(1500);
                double original, shifted, steadiest;
                Measure(out original, out shifted, out steadiest);
                double before = original;
                Check(before > 0.001, string.Format("tone reaches the speakers while off: {0:F5}", before));

                engine.SetSource("pt-tone");
                engine.SetSemitones(12);
                engine.SetEnabled(true);
                Thread.Sleep(1500);
                Measure(out original, out shifted, out steadiest);
                log.Add("      status: " + engine.Current.Text);
                Check(shifted > before * 0.5, string.Format("shifted tone (2 kHz) level {0:F5}", shifted));
                Check(steadiest > before * 0.5, string.Format("no gaps: weakest 0.1 s window {0:F5}", steadiest));
                Check(original < before * 0.02, string.Format("original (1 kHz) silenced: {0:F6}", original));

                engine.SetSemitones(0);
                Thread.Sleep(1000);
                Measure(out original, out shifted, out steadiest);
                double change = 20 * Math.Log10(original / before);
                Check(Math.Abs(change) < 1, string.Format("loudness with no shift: {0:+0.0;-0.0} dB compared with off", change));
                engine.SetSemitones(12);

                engine.SetEnabled(false);
                Thread.Sleep(1500);
                Measure(out original, out shifted, out steadiest);
                Check(original > before * 0.9 && shifted < before * 0.02, string.Format("off again: original back at {0:F5}", original));
                Check(ChannelLevel(tone.Id) == 1f, "off again: app volume restored");

                // The app closes while lowered: switching off must still restore its saved volume.
                engine.SetEnabled(true);
                Thread.Sleep(800);
                tone.Kill(); tone.WaitForExit();
                Thread.Sleep(500);
                engine.SetEnabled(false);
                Thread.Sleep(2000);
                tone = Tone();
                Thread.Sleep(1500);
                Check(ChannelLevel(tone.Id) == 1f, "app closed while shifting reopens at full volume");

                // "All system audio" picks the tone up too.
                engine.SetSource("");
                engine.SetEnabled(true);
                Thread.Sleep(1500);
                Measure(out original, out shifted, out steadiest);
                Check(shifted > before * 0.5 && original < before * 0.05,
                    string.Format("all system audio: shifted {0:F5}, original {1:F6}", shifted, original));
            }
            finally
            {
                engine.Shutdown();
                if (!tone.HasExited) tone.Kill();
            }
        }
    }
}
