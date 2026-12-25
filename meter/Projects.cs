// The progress of the person's own projects. Each project is a small temporary file that lives with the program's
// settings. Claude can hand over a new one through a folder in Documents, and finished ones clear themselves away.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace ClaudeMeter
{
    class Project
    {
        public string Name = "", Path;
        public int Percent;
        public string State;    // a chat has no percentage, only what it is doing: one of the words in ChatWatch
        public int Done, Total; // steps ticked off; Total 0 means the number was entered by hand

        public static readonly string Dir = System.IO.Path.Combine(Settings.Dir, "Projects");
        static readonly string Documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        public static readonly string Inbox = System.IO.Path.Combine(Documents, "Claude Meter", "Projects");
        public static readonly string OldDir = System.IO.Path.Combine(Documents, "Claude Projects"); // used by 0.0.5, and a list may still be saved there

        // What to tell a chat, so that it keeps its progress on the meter.
        public static string Message
        {
            get
            {
                return "Please show your progress on my Claude Meter. Keep a checklist of every step of this work in a file on my PC, in this folder:\r\n" + Inbox
                    + "\r\nName the file after this chat, for example \"Website.md\". Write one step per line, as \"- [ ] step\", or \"- [x] step\" once it is done. "
                    + "Save the whole list there again each time a step is finished, including the last one. "
                    + "The meter takes the file away as soon as it has read it, so a missing file is normal: just save it again. "
                    + "If you can't save files on my PC, tell me what to connect.";
            }
        }

        // What the meter shows for it.
        public string Reading { get { return State ?? Percent + "%"; } }
        public string Phrase
        {
            get
            {
                if (State != null) return State == ChatWatch.Waiting ? "waiting for you" : State.ToLowerInvariant();
                return Percent + "% done" + (Total > 0 ? ", " + Done + " of " + Total + " steps" : "");
            }
        }

        static readonly Regex Step = new Regex(@"^[ \t]*(?:[-*+]|\d+[.)])[ \t]+\[[ \t]*([xX\u2713\u2714\u2705]?)\uFE0F?[ \t]*\][ \t]+\S", RegexOptions.Multiline);
        static readonly Regex Line = new Regex(@"^([ \t#>*_-]*progress[ \t*_]*:[ \t*_]*)(\d{1,3})([ \t]*%)", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        // Null when the text says nothing about progress.
        public static Project Parse(string name, string text)
        {
            var p = new Project { Name = name };
            foreach (Match m in Step.Matches(text))
            {
                p.Total++;
                if (m.Groups[1].Length > 0) p.Done++;
            }
            if (p.Total > 0) { p.Percent = p.Done * 100 / p.Total; return p; } // rounded down: 100 means finished
            Match line = Line.Match(text);
            if (!line.Success) return null;
            p.Percent = Math.Min(100, int.Parse(line.Groups[2].Value));
            return p;
        }

        public static List<Project> Load(string dir)
        {
            var list = new List<Project>();
            if (!Directory.Exists(dir)) return list;
            string[] files = Directory.GetFiles(dir);
            Array.Sort(files, StringComparer.CurrentCultureIgnoreCase);
            foreach (string file in files)
            {
                string kind = System.IO.Path.GetExtension(file).ToLowerInvariant();
                if (kind != ".md" && kind != ".txt") continue;
                try
                {
                    if (new FileInfo(file).Length > 500000) continue;
                    Project p = Parse(System.IO.Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
                    if (p == null) continue;
                    p.Path = file;
                    list.Add(p);
                }
                catch (IOException) { } // being saved right now: it is read again soon
                catch (UnauthorizedAccessException) { }
                if (list.Count == 30) break;
            }
            return list;
        }

        // Moves project files into the program's own folder, over older ones with the same name.
        public static void Collect(string from, string dir, bool last)
        {
            foreach (Project p in Load(from))
                try
                {
                    Directory.CreateDirectory(dir);
                    string to = System.IO.Path.Combine(dir, System.IO.Path.GetFileName(p.Path));
                    File.Copy(p.Path, to, true);
                    File.SetLastWriteTimeUtc(to, DateTime.UtcNow);
                    File.Delete(p.Path);
                }
                catch (IOException) { } // tried again soon
                catch (UnauthorizedAccessException) { }
            if (!last) return; // Claude may be about to save another one there
            try { if (Directory.Exists(from) && Directory.GetFileSystemEntries(from).Length == 0) Directory.Delete(from); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // Finished projects stay for a day, then go to the Recycle Bin.
        public static void ClearFinished(string dir, DateTime now)
        {
            foreach (Project p in Load(dir))
                if (p.Percent >= 100 && now - File.GetLastWriteTimeUtc(p.Path) > TimeSpan.FromDays(1)) Native.Recycle(p.Path);
        }

        // Returns what went wrong, or null.
        public static string Add(string dir, string name)
        {
            var clean = new StringBuilder();
            foreach (char c in name.Trim()) if (Array.IndexOf(System.IO.Path.GetInvalidFileNameChars(), c) < 0) clean.Append(c);
            name = clean.ToString().Trim(' ', '.');
            if (name.Length == 0) return "Type a name for the project first.";
            if (name.Length > 60) name = name.Substring(0, 60).Trim();
            try
            {
                Directory.CreateDirectory(dir);
                using (var s = new FileStream(System.IO.Path.Combine(dir, name + ".md"), FileMode.CreateNew))
                using (var w = new StreamWriter(s)) w.Write("# " + name + "\r\n\r\nProgress: 0%\r\n");
                return null;
            }
            catch (IOException) { return "There is already a project with that name, or its file can't be made."; }
            catch (Exception e) { return e.Message; }
        }

        // Ticks off every step that is left.
        public void Finish()
        {
            string text = File.ReadAllText(Path);
            File.WriteAllText(Path, Step.Replace(text, m => m.Groups[1].Length > 0 ? m.Value : new Regex(@"\[[ \t]*\]").Replace(m.Value, "[x]", 1)));
        }

        // Changes only the number, and leaves the rest of the file as it is.
        public void SetPercent(int percent)
        {
            string text = File.ReadAllText(Path);
            File.WriteAllText(Path, Line.Replace(text, m => m.Groups[1].Value + percent + m.Groups[3].Value, 1));
        }
    }

    // Follows the Claude Code chats on this PC through "claude agents --json --all", which Anthropic documents for
    // other programs: https://code.claude.com/docs/en/agent-view#read-session-state-from-a-script
    class ChatWatch
    {
        public const string Working = "WORKING", Waiting = "WAITING", Finished = "DONE", Failed = "FAILED";

        class Seen { public Project Chat; public DateTime Ended = DateTime.MaxValue; }
        readonly Dictionary<string, Seen> seen = new Dictionary<string, Seen>();
        DateTime nextRead = DateTime.MinValue;
        int misses;

        public List<Project> Read(string workDir, DateTime now)
        {
            if (now >= nextRead)
            {
                string claude = UsageReader.FindClaude(), output, error;
                bool answered = claude != null && UsageReader.Run(claude, "agents --json --all", workDir, 20000, out output, out error) && Update(output, workDir, now);
                misses = answered ? 0 : misses + 1;
                // Try again soon at first, then rarely: an older Claude Code can't answer this.
                nextRead = now.AddSeconds(answered ? 55 : misses < 4 ? 15 : 600);
            }
            return Now(now);
        }

        // Chats at work, and for ten minutes those that were at work and ended.
        public List<Project> Now(DateTime now)
        {
            var list = new List<Project>();
            foreach (string id in new List<string>(seen.Keys))
                if (seen[id].Ended != DateTime.MaxValue && now - seen[id].Ended > TimeSpan.FromMinutes(10)) seen.Remove(id);
                else list.Add(seen[id].Chat);
            return list;
        }

        public bool Update(string output, string workDir, DateTime now)
        {
            object[] rows = null;
            int start = output.IndexOf('[');
            try { if (start >= 0) rows = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(output.Substring(start)) as object[]; }
            catch (Exception) { }
            if (rows == null) return false; // an older Claude Code, or no answer: keep what was known
            var active = new List<string>();
            var failed = new List<string>();
            foreach (object row in rows)
            {
                Func<string, string> get = key => Convert.ToString(UsageReader.Get(row, key), CultureInfo.InvariantCulture) ?? "";
                string id = get("sessionId"), cwd = get("cwd"), state = get("state"), status = get("status");
                if (id.Length == 0) id = get("id").Length > 0 ? get("id") : get("pid");
                if (id.Length == 0 || string.Equals(cwd.TrimEnd('\\'), workDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue; // that is this app asking
                if (state == "failed" || state == "stopped") failed.Add(id);
                string doing = state == "blocked" || status == "waiting" ? Waiting : state == "working" || (state.Length == 0 && status == "busy") ? Working : null;
                if (doing == null) continue;
                string name = get("name");
                if (name.Length == 0) name = cwd.TrimEnd('\\', '/').Substring(cwd.TrimEnd('\\', '/').LastIndexOfAny(new[] { '\\', '/' }) + 1);
                if (name.Length == 0) name = "Claude Code";
                active.Add(id);
                seen[id] = new Seen { Chat = new Project { Name = name, State = doing } };
            }
            foreach (string id in new List<string>(seen.Keys))
                if (!active.Contains(id) && seen[id].Ended == DateTime.MaxValue)
                    seen[id] = new Seen { Chat = new Project { Name = seen[id].Chat.Name, State = failed.Contains(id) ? Failed : Finished }, Ended = now };
            return true;
        }
    }

    class ProjectForm : IronForm
    {
        const int Rows = 8;
        readonly Settings settings;
        readonly string dir;
        readonly int atWork;
        readonly List<Action> apply = new List<Action>();
        string note = "";

        public ProjectForm(Settings settings, string dir, int atWork) : base("Projects and chats", 520, 400)
        {
            this.settings = settings;
            this.dir = dir;
            this.atWork = atWork;
            Build();
            FormClosing += delegate { Apply(); };
        }

        void Apply()
        {
            foreach (Action a in apply)
                try { a(); }
                catch (Exception e) { note = e.Message; }
            apply.Clear();
        }

        void Build()
        {
            SuspendLayout();
            while (Controls.Count > 0) Controls[0].Dispose();
            List<Project> projects = Project.Load(dir);
            int rows = Math.Min(Rows, projects.Count);
            float y = 134 + Math.Max(1, rows) * 38;
            ClientSize = new Size(Iron.Px(520), Iron.Px(y + 222));
            Put(new IronLabel { Text = "Tick the projects to show. A checklist counts itself. Finished projects clear away after a day." }, 34, 74, 452, 56);
            if (rows == 0) Put(new IronLabel { Text = "No projects yet. Type a name below and click Add.", Ink = Painter.Good }, 34, 138, 452, 26);
            for (int i = 0; i < rows; i++)
            {
                Project p = projects[i];
                bool shown = !settings.HiddenProjects.Contains(p.Name);
                var tick = Put(new IronCheck(Painter.Short(p.Name, p.Total > 0 ? 18 : 26), shown), 34, 134 + i * 38, p.Total > 0 ? 206 : 290, 32);
                IronNumber number = null;
                if (p.Total == 0) number = Put(new IronNumber(p.Percent) { Max = 100 }, 340, 134 + i * 38, 146, 32);
                else
                {
                    Put(new IronLabel { Text = p.Done + " of " + p.Total + ", " + p.Percent + "%", Ink = Painter.Good }, 250, 141 + i * 38, 126, 24);
                    if (p.Done < p.Total)
                        Put(new IronButton("Finish"), 382, 134 + i * 38, 104, 32).Click += delegate
                        {
                            note = "";
                            Apply();
                            try { p.Finish(); }
                            catch (Exception e) { note = e.Message; }
                            BeginInvoke((Action)Build);
                        };
                }
                if (number != null) number.Value = p.Percent;
                apply.Add(delegate
                {
                    settings.HiddenProjects.Remove(p.Name);
                    if (!tick.Checked) settings.HiddenProjects.Add(p.Name);
                    if (number != null && number.Value != p.Percent) p.SetPercent(number.Value);
                });
            }
            var frame = Put(new IronField(), 34, y + 6, 336, 34);
            var add = Put(new IronButton("Add"), 382, y + 6, 104, 34);
            add.Click += delegate
            {
                note = "";
                Apply();
                note = Project.Add(dir, frame.Box.Text) ?? note;
                BeginInvoke((Action)Build); // the button itself is replaced
            };
            Put(new IronLabel { Text = "Seconds before the next one:" }, 34, y + 60, 300, 24);
            var seconds = Put(new IronNumber(settings.RotateSeconds) { Min = 3, Max = 60, Unit = "s" }, 340, y + 54, 146, 32);
            apply.Add(delegate { settings.RotateSeconds = seconds.Value; });
            var chats = Put(new IronCheck("Show Claude Code chats at work on this PC", settings.TrackChats), 34, y + 94, 452, 32);
            apply.Add(delegate { settings.TrackChats = chats.Checked; });
            string more = projects.Count > Rows ? (projects.Count - Rows) + " more in the folder. " : "";
            if (settings.TrackChats && atWork == 0) more += "No Claude Code chat is at work on this PC now. For any other chat, click Copy message and paste it there.";
            var say = Put(new IronLabel { Text = note.Length > 0 ? note : more, Ink = Painter.Good }, 34, y + 132, 452, 40);
            var open = Put(new IronButton("Open folder"), 34, y + 174, 140, 36);
            open.Click += delegate
            {
                try { Directory.CreateDirectory(dir); Process.Start(dir); }
                catch (Exception) { }
            };
            var copy = Put(new IronButton("Copy message"), 184, y + 174, 150, 36);
            copy.Click += delegate
            {
                try { Clipboard.SetText(Project.Message); say.Text = "Copied. Paste it into a Claude chat that can reach this PC."; }
                catch (Exception) { say.Text = "Couldn't copy. Try again."; }
                say.Invalidate();
            };
            var done = Put(new IronButton("Done") { DialogResult = DialogResult.OK }, 382, y + 174, 104, 36);
            CancelButton = done;
            AcceptButton = add;
            ResumeLayout();
            Dress();
            ActiveControl = frame.Box;
        }
    }

    // A box to type in.
    class IronField : Panel
    {
        public readonly TextBox Box = new TextBox();

        public IronField()
        {
            Box.BorderStyle = BorderStyle.None;
            Box.MaxLength = 60;
            Box.BackColor = Iron.Glass;
            Box.ForeColor = Painter.Good;
            Box.Font = new Font("Segoe UI", 15 * Iron.Scale, FontStyle.Regular, GraphicsUnit.Pixel);
            Controls.Add(Box);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Box.SetBounds(Iron.Px(12), (Height - Box.PreferredHeight) / 2, Width - Iron.Px(24), Box.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Iron.Metal);
            Painter.Smooth(e.Graphics);
            Iron.Frame(e.Graphics, new RectangleF(1, 1, Width - 3, Height - 3), Iron.Glass, Painter.Brass, 5 * Iron.Scale);
        }
    }
}
