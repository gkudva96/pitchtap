// Process names, parents and friendly names.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace PitchTap
{
    static class Processes
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Entry
        {
            public int Size, Usage, Pid;
            public IntPtr Heap;
            public int Module, Threads, Parent, Priority, Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Exe;
        }

        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(int flags, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr snapshot, ref Entry entry);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr snapshot, ref Entry entry);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageNameW(IntPtr process, int flags, StringBuilder path, ref int size);

        static readonly Dictionary<string, string> friendly = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static string rootKey = "";
        static List<int> rootCache = new List<int>();

        /// The program's file name without ".exe". (Process.ProcessName lists every process on each call.)
        public static string Name(int pid)
        {
            var path = Path(pid);
            if (path != null) return global::System.IO.Path.GetFileNameWithoutExtension(path);
            try { using (var p = Process.GetProcessById(pid)) return p.ProcessName; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        public static string Path(int pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid); // query limited information
            if (h == IntPtr.Zero) return null;
            var path = new StringBuilder(1024);
            int size = path.Capacity;
            bool ok = QueryFullProcessImageNameW(h, 0, path, ref size);
            CloseHandle(h);
            return ok ? path.ToString() : null;
        }

        /// "msedge" -> "Microsoft Edge", from the program's own description.
        public static string Friendly(string exe)
        {
            lock (friendly)
            {
                string name;
                if (friendly.TryGetValue(exe, out name)) return name;
                foreach (var p in Process.GetProcessesByName(exe))
                {
                    var path = Path(p.Id);
                    p.Dispose();
                    if (path == null) continue;
                    try
                    {
                        var description = FileVersionInfo.GetVersionInfo(path).FileDescription;
                        if (!string.IsNullOrWhiteSpace(description)) return friendly[exe] = description.Trim();
                    }
                    catch (System.IO.FileNotFoundException) { }
                }
                return exe;
            }
        }

        /// One capture covers a process and its children, so start from the top-most process of the same name
        /// (a browser's main process rather than its audio helper) and never capture inside another capture.
        public static List<int> Roots(List<Session> sessions)
        {
            var pids = new List<int>();
            foreach (var s in sessions) if (!pids.Contains(s.Pid)) pids.Add(s.Pid);
            pids.Sort();
            string key = string.Join(",", pids);
            if (key == rootKey) return rootCache;

            var parent = new Dictionary<int, int>();
            var name = new Dictionary<int, string>();
            IntPtr snapshot = CreateToolhelp32Snapshot(2, 0);
            var entry = new Entry { Size = Marshal.SizeOf(typeof(Entry)) };
            for (bool more = Process32FirstW(snapshot, ref entry); more; more = Process32NextW(snapshot, ref entry))
            {
                parent[entry.Pid] = entry.Parent;
                name[entry.Pid] = entry.Exe;
            }
            CloseHandle(snapshot);

            var roots = new List<int>();
            foreach (var pid in pids)
            {
                int top = pid;
                var seen = new HashSet<int>();
                while (seen.Add(top) && parent.ContainsKey(top) && name.ContainsKey(parent[top]) && name.ContainsKey(top)
                    && string.Equals(name[parent[top]], name[top], StringComparison.OrdinalIgnoreCase))
                    top = parent[top];
                if (!roots.Contains(top)) roots.Add(top);
            }
            var result = new List<int>();
            foreach (var pid in roots)
            {
                bool covered = false;
                int up = pid;
                var seen = new HashSet<int>();
                while (seen.Add(up) && parent.ContainsKey(up))
                {
                    up = parent[up];
                    if (roots.Contains(up)) { covered = true; break; }
                }
                if (!covered) result.Add(pid);
            }
            rootKey = key;
            return rootCache = result;
        }
    }
}
