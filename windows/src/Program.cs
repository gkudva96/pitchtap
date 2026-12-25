// Entry point: tray icon, global shortcuts, the crash watchdog and the self-tests.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("PitchTap")]
[assembly: AssemblyDescription("PitchTap")]
[assembly: AssemblyProduct("PitchTap")]

namespace PitchTap
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int key);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            // Capturing an app includes everything it started. Restart once, so that PitchTap's parent has exited and
            // no capture (of Explorer, or of a browser PitchTap was opened from) can contain PitchTap's own output.
            if (args.Length == 0 || args[0] == "--show" || args[0] == "--probe")
                if (Environment.GetEnvironmentVariable("PITCHTAP_DETACHED") != "1")
                {
                    var again = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
                        string.Join(" ", Array.ConvertAll(args, delegate (string a) { return "\"" + a + "\""; })))
                    { UseShellExecute = false };
                    again.EnvironmentVariables["PITCHTAP_DETACHED"] = "1";
                    Process.Start(again);
                    return 0;
                }
            Environment.SetEnvironmentVariable("PITCHTAP_DETACHED", null);
            if (args.Length > 1 && args[0] == "--start-watch") { Launch("--watch " + args[1]); return 0; }
            if (args.Length > 0 && args[0] == "--watch") { Watch(int.Parse(args[1])); return 0; }
            if (args.Length > 0 && args[0] == "--restore") { OnMta(Session.RestoreAll); return 0; }
            if (args.Length > 0 && args[0] == "--tone") { Tone(); return 0; }
            if (args.Length > 0 && args[0] == "--selftest") return SelfTest.Run(args.Length > 1 ? args[1] : "selftest.txt");

            if (args.Length > 2 && args[0] == "--probe") { SelfTest.Probe(args[1], args[2]); return 0; }
            if (args.Length > 2 && args[0] == "--levels")
            {
                OnMta(delegate { File.WriteAllText(args[1], SelfTest.Levels(args[2])); });
                return 0;
            }

            if (args.Length > 1 && args[0] == "--bench") return Bench.Run(args[1], args.Length > 2 ? int.Parse(args[2]) : 60);
            if (args.Length > 0 && args[0] == "--render") { Render(); return 0; }

            if (args.Length > 0 && args[0] == "--quit") { QuitRunning(); return 0; }

            bool first;
            var mutex = new Mutex(true, "PitchTap", out first);
            if (!first) return 0;
            SetProcessDPIAware();
            // Started through a helper that exits at once, so the watchdog isn't PitchTap's child: Task Manager's "End
            // process tree" would otherwise end both and leave the app silent.
            Launch("--start-watch " + Process.GetCurrentProcess().Id);

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var engine = new Engine();
            var model = new Model(engine);
            var flyout = new Flyout(model, engine);

            var tray = new Forms.NotifyIcon { Visible = true };
            Action update = delegate
            {
                var old = tray.Icon;
                tray.Icon = TrayIcon(model.Enabled);
                if (old != null) { DestroyIcon(old.Handle); old.Dispose(); }
                string shift = !model.Enabled ? "off" : model.Original ? "original" : Model.Signed(model.Semitones) +
                    (model.Cents == 0 ? "" : " " + Model.Signed(model.Cents) + "¢");
                tray.Text = "PitchTap: " + shift;
            };
            model.Changed += update;
            update();
            tray.MouseUp += delegate (object s, Forms.MouseEventArgs e)
            {
                // Clicking the icon while the flyout is open first deactivates (hides) it; don't reopen it.
                if (flyout.Window.IsVisible) flyout.Hide();
                else if (e.Button == Forms.MouseButtons.Right || (DateTime.UtcNow - flyout.HiddenAt).TotalMilliseconds > 300) flyout.Show();
            };

            var hotkeys = new HwndSource(new HwndSourceParameters("PitchTap hotkeys") { Width = 0, Height = 0, WindowStyle = 0 });
            var actions = new Dictionary<int, Action>();
            int[] keys = { 0x26, 0x28, 0x24, 0x42 }; // Up, Down, Home, B
            actions[1] = delegate { model.Nudge(1); };
            actions[2] = delegate { model.Nudge(-1); };
            actions[3] = delegate { model.Reset(); };
            actions[4] = delegate { model.SetOriginal(!model.Original); };
            for (int i = 0; i < keys.Length; i++)
                if (!RegisterHotKey(hotkeys.Handle, i + 1, 0x0002 | 0x0001, keys[i])) // Ctrl + Alt
                    flyout.HotkeyWarning = "Some Ctrl+Alt shortcuts are taken by another program.";
            hotkeys.AddHook(delegate (IntPtr h, int message, IntPtr w, IntPtr l, ref bool handled)
            {
                Action action;
                if (message == 0x0312 && actions.TryGetValue(w.ToInt32(), out action)) { action(); handled = true; }
                return IntPtr.Zero;
            });

            // The installer and uninstaller run "PitchTap.exe --quit" so volumes are restored before files change.
            var quit = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEvent);
            ThreadPool.RegisterWaitForSingleObject(quit, delegate { app.Dispatcher.BeginInvoke(new Action(app.Shutdown)); }, null, -1, true);
            if (Startup.Enabled) Startup.Enabled = true; // follow the program if it moved (installed over a copy)
            Updater.Start(app);
            app.SessionEnding += delegate { engine.Shutdown(); };
            app.Exit += delegate { Updater.Stop(); engine.Shutdown(); tray.Visible = false; tray.Dispose(); };
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\PitchTap"))
                if (k.GetValue("welcomeShown") == null) { k.SetValue("welcomeShown", 1); Welcome.Show(); }
            if (args.Length > 0 && args[0] == "--show") flyout.Show();
            app.Run();
            GC.KeepAlive(mutex);
            return 0;
        }

        const string QuitEvent = "PitchTapQuit";

        /// Asks the running PitchTap to quit and waits until it and its watchdog are gone.
        static void QuitRunning()
        {
            EventWaitHandle quit;
            if (EventWaitHandle.TryOpenExisting(QuitEvent, out quit)) quit.Set();
            var me = Process.GetCurrentProcess();
            for (var clock = Stopwatch.StartNew(); clock.ElapsedMilliseconds < 10000; Thread.Sleep(200))
                if (Process.GetProcessesByName("PitchTap").Length <= 1) return;
            foreach (var p in Process.GetProcessesByName("PitchTap")) // stuck: end it, then restore here
                if (p.Id != me.Id) try { p.Kill(); p.WaitForExit(3000); } catch (System.ComponentModel.Win32Exception) { } catch (InvalidOperationException) { }
            OnMta(Session.RestoreAll);
        }

        /// Saves the flyout and welcome window as images (does not change any setting).
        static void Render()
        {
            new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var engine = new Engine();
            var model = new Model(engine);
            var flyout = new Flyout(model, engine);
            foreach (bool dark in new[] { true, false })
            {
                Theme.Force = dark;
                flyout.Render(dark ? "flyout-dark.png" : "flyout-light.png");
                Welcome.Render(dark ? "welcome-dark.png" : "welcome-light.png");
            }
            engine.Shutdown();
        }

        static void Launch(string arguments)
        {
            Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, arguments) { UseShellExecute = false });
        }

        /// If PitchTap is killed, turn the apps it had lowered back up.
        static void Watch(int pid)
        {
            try { Process.GetProcessById(pid).WaitForExit(); }
            catch (ArgumentException) { }
            OnMta(Session.RestoreAll);
        }

        static void OnMta(Action action)
        {
            var thread = new Thread(delegate () { action(); });
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            thread.Join();
        }

        /// The note-and-tuning-fork glyph from design/logo.svg, in the same 1024-unit coordinates.
        static Icon TrayIcon(bool active)
        {
            using (var bitmap = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float scale = 32f / 690;
                g.TranslateTransform(16, 0);
                g.ScaleTransform(scale, scale);
                g.TranslateTransform(-540, -190);
                Color top = active ? Color.FromArgb(0xFF, 0xD0, 0x60) : Color.FromArgb(0x9A, 0x9A, 0xA0);
                Color bottom = active ? Color.FromArgb(0xF0, 0x80, 0x20) : Color.FromArgb(0x80, 0x80, 0x88);
                using (var brush = new LinearGradientBrush(new PointF(0, 190), new PointF(0, 880), top, bottom))
                using (var pen = new Pen(brush, 80) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    using (var fork = new GraphicsPath())
                    {
                        fork.AddLine(450, 236, 450, 414);
                        fork.AddArc(450, 324, 180, 180, 180, -180);
                        fork.AddLine(630, 414, 630, 236);
                        g.DrawPath(pen, fork);
                    }
                    g.DrawLine(pen, 540, 504, 540, 770);
                    var state = g.Save();
                    g.TranslateTransform(478, 782);
                    g.RotateTransform(-24);
                    g.FillEllipse(brush, -125, -95, 250, 190);
                    g.Restore(state);
                    if (active)
                    {
                        g.DrawBezier(pen, 320, 262, 270, 300, 270, 380, 320, 418);
                        g.DrawBezier(pen, 760, 262, 810, 300, 810, 380, 760, 418);
                    }
                }
                return Icon.FromHandle(bitmap.GetHicon());
            }
        }

        /// A quiet looping 1 kHz tone, used by the live self-test as "another app".
        static void Tone()
        {
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            const int n = 48000;
            w.Write(0x46464952); w.Write(36 + n * 2); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(48000); w.Write(96000); w.Write((short)2); w.Write((short)16);
            w.Write(0x61746164); w.Write(n * 2);
            for (int i = 0; i < n; i++) w.Write((short)(1000 * Math.Sin(2 * Math.PI * 1000 * i / 48000.0)));
            stream.Position = 0;
            new SoundPlayer(stream).PlayLooping();
            Thread.Sleep(300000); // longer than any test; the tests end it themselves
        }
    }
}
