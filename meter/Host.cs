// The meter as a part of Hey Claude. Hey Claude starts it with --host, sends it orders as single lines, and reads what it finds out the same way.
// Then Hey Claude owns the icon by the clock, the updates and starting with Windows; when Hey Claude ends, so does this.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ClaudeMeter
{
    static class Host
    {
        public static bool On;
        static StreamWriter pipe;
        static readonly object gate = new object();
        static readonly Dictionary<string, string> last = new Dictionary<string, string>();

        // Starts to listen. Each line reaches the window on its own thread; null means that Hey Claude is gone.
        public static void Listen(Form window, Action<string> order)
        {
            var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
            var t = new Thread(delegate ()
            {
                for (;;)
                {
                    string line;
                    try { line = input.ReadLine(); } catch (IOException) { line = null; }
                    try { window.BeginInvoke(order, line); } catch (InvalidOperationException) { return; }
                    if (line == null) return;
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        public static void Say(string what, object more)
        {
            if (!On) return;
            string text = more as string ?? new JavaScriptSerializer().Serialize(more);
            lock (gate)
            {
                try
                {
                    if (pipe == null) pipe = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
                    pipe.WriteLine(what + "\t" + text.Replace('\r', ' ').Replace('\n', ' '));
                }
                catch (IOException) { } // it is closing
            }
        }

        // Asks Hey Claude to open its window. This program was just clicked, so it may put a window in front, and it passes that right on.
        public static void Open(string page) { Native.AllowSetForegroundWindow(-1); Say("open", page); }

        // The same, but only when it is news.
        public static void Tell(string what, object more)
        {
            string text = new JavaScriptSerializer().Serialize(more), was;
            if (last.TryGetValue(what, out was) && was == text) return;
            last[what] = text;
            Say(what, text);
        }

        static long Milliseconds(DateTime t) { return (long)(t - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds; }

        public static object Usage(State state, string detail, Report r, DateTime readAt)
        {
            var limits = new List<object>();
            if (r != null)
                foreach (Limit l in r.Limits)
                    limits.Add(new { kind = l.Kind, name = l.Name, used = Math.Round(l.Used, 1), resets = l.ResetsAt.HasValue ? Milliseconds(l.ResetsAt.Value) : 0 });
            return new
            {
                state = state.ToString(), detail = Painter.Short(detail ?? "", 160), at = r == null ? 0 : Milliseconds(readAt), limits,
                extra = r != null && r.HasExtra ? new { used = r.ExtraUsed, limit = r.ExtraLimit, currency = r.Currency } : null
            };
        }

        // ---- out loud, with the voice that Windows has ----
        static object voice;

        // Says it without waiting for the end. False when this PC has no voice.
        public static bool Speak(string text)
        {
            try
            {
                if (voice == null) voice = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice", true));
                voice.GetType().InvokeMember("Speak", System.Reflection.BindingFlags.InvokeMethod, null, voice, new object[] { text, 1 | 2 | 16 }); // at once, instead of what it was saying, plain text
                return true;
            }
            catch (Exception) { voice = null; return false; }
        }

        // ---- the separate Claude Meter that was there before ----
        static string OldFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\Claude Meter"); } }
        static string Remover { get { return Path.Combine(OldFolder, "unins000.exe"); } }

        // This one is called HeyClaudeMeter.exe, so whatever is called ClaudeMeter.exe is the separate one.
        static List<Process> OldOnes()
        {
            int here = Process.GetCurrentProcess().SessionId;
            var found = new List<Process>();
            foreach (Process p in Process.GetProcessesByName("ClaudeMeter"))
                try { if (p.SessionId == here && p.MainModule.FileVersionInfo.ProductName == "Claude Meter") found.Add(p); }
                catch (Exception) { }
            return found;
        }

        public static string Old() { return File.Exists(Remover) ? "installed" : OldOnes().Count > 0 ? "running" : "none"; }

        // Closes it and takes it off this PC. Its settings and projects stay: this one goes on with them.
        public static string Retire()
        {
            try
            {
                foreach (Process p in OldOnes()) { p.Kill(); p.WaitForExit(5000); }
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                    if (k != null && k.GetValue("ClaudeMeter") != null) k.DeleteValue("ClaudeMeter");
                if (File.Exists(Remover))
                {
                    using (Process u = Process.Start(new ProcessStartInfo(Remover, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART") { UseShellExecute = false }))
                        if (u != null) u.WaitForExit(60000);
                    for (int i = 0; i < 40 && File.Exists(Remover); i++) Thread.Sleep(250); // it deletes itself a moment later
                }
                return Old() == "none" ? "gone" : "still there";
            }
            catch (Exception e) { return "failed: " + e.Message; }
        }
    }
}
