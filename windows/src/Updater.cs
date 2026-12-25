// Automatic updates with WinSparkle, the Windows counterpart of the Mac app's Sparkle. The feed, key and version
// come from BuildInfo.cs, which build.ps1 writes.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace PitchTap
{
    static class Updater
    {
        const string Dll = "WinSparkle.dll";
        const CallingConvention C = CallingConvention.Cdecl;

        [UnmanagedFunctionPointer(C)] delegate int CanShutdown();
        [UnmanagedFunctionPointer(C)] delegate void Shutdown();

        [DllImport(Dll, CallingConvention = C, CharSet = CharSet.Ansi)] static extern void win_sparkle_set_appcast_url(string url);
        [DllImport(Dll, CallingConvention = C, CharSet = CharSet.Ansi)] static extern int win_sparkle_set_eddsa_public_key(string key);
        [DllImport(Dll, CallingConvention = C, CharSet = CharSet.Unicode)]
        static extern void win_sparkle_set_app_details(string company, string app, string version);
        [DllImport(Dll, CallingConvention = C)] static extern void win_sparkle_set_automatic_check_for_updates(int on);
        [DllImport(Dll, CallingConvention = C)] static extern void win_sparkle_set_can_shutdown_callback(CanShutdown callback);
        [DllImport(Dll, CallingConvention = C)] static extern void win_sparkle_set_shutdown_request_callback(Shutdown callback);
        [DllImport(Dll, CallingConvention = C)] static extern void win_sparkle_init();
        [DllImport(Dll, CallingConvention = C)] static extern void win_sparkle_cleanup();
        [DllImport(Dll, CallingConvention = C)] static extern void win_sparkle_check_update_with_ui();

        // Kept in fields so the native side never calls a collected delegate.
        static CanShutdown canShutdown;
        static Shutdown shutdown;

        public static void Start(Application app)
        {
            win_sparkle_set_appcast_url(BuildInfo.Feed);
            win_sparkle_set_eddsa_public_key(BuildInfo.PublicKey);
            win_sparkle_set_app_details("gkudva96", "PitchTap", BuildInfo.Version);
            canShutdown = delegate { return 1; };
            shutdown = delegate { app.Dispatcher.BeginInvoke(new Action(app.Shutdown)); };
            win_sparkle_set_can_shutdown_callback(canShutdown);
            win_sparkle_set_shutdown_request_callback(shutdown);
            // Daily checks are on unless turned off in the menu, like the Mac app.
            win_sparkle_set_automatic_check_for_updates(Automatic ? 1 : 0);
            win_sparkle_init();
        }

        public static void Stop() { win_sparkle_cleanup(); }
        public static void Check() { win_sparkle_check_update_with_ui(); }

        public static bool Automatic
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\PitchTap")) return k == null || (int)k.GetValue("autoUpdate", 1) != 0; }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\PitchTap")) k.SetValue("autoUpdate", value ? 1 : 0);
                win_sparkle_set_automatic_check_for_updates(value ? 1 : 0);
            }
        }
    }
}
