// Test stand-in for Claude Code, not the real program. It answers "/usage", "auth status" and "agents" from files that the test writes, and goes nowhere near the internet.
// %TEMP%\lab-code\mode.txt: ok | slow <ms> | stuck | garbage | signedout | noplan      usage.txt: what "/usage" prints      asked.txt: what it was asked, and when
using System; using System.IO; using System.Text; using System.Threading;
static class Code {
  static string Read(string f, string other) { for (int i = 0; i < 5; i++) try { return File.ReadAllText(f).Trim(); } catch (FileNotFoundException) { return other; } catch (IOException) { Thread.Sleep(20); } return other; }
  static void Out(string t) { byte[] b = new UTF8Encoding(false).GetBytes(t); using (Stream o = Console.OpenStandardOutput()) o.Write(b, 0, b.Length); }
  static int Main(string[] a) {
    string dir = Path.Combine(Path.GetTempPath(), "lab-code"), line = string.Join(" ", a), mode = Read(Path.Combine(dir, "mode.txt"), "ok"); Directory.CreateDirectory(dir);
    try { using (var w = new StreamWriter(new FileStream(Path.Combine(dir, "asked.txt"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite))) w.WriteLine((DateTime.UtcNow.Ticks - 621355968000000000L) / 10000 + " " + line); } catch (IOException) { }
    if (line.StartsWith("auth status")) { Out(mode == "signedout" ? "{\"loggedIn\": false}" : "{\"loggedIn\": true}"); return 0; }
    if (line.StartsWith("agents")) { Out("[]"); return 0; }
    if (line.IndexOf("/usage", StringComparison.Ordinal) < 0) return 0;
    if (mode == "stuck") Thread.Sleep(Timeout.Infinite); if (mode.StartsWith("slow ")) Thread.Sleep(int.Parse(mode.Substring(5)));
    if (mode == "garbage") { Out("usage_report {{{ \u0007 not json \u00e9\u4e2d\n<html>502</html>\n"); return 0; }
    if (mode == "signedout") { Out("{\"type\":\"system\"}\n{\"type\":\"result\",\"is_error\":true,\"result\":\"Not signed in\"}\n"); return 1; }
    if (mode == "noplan") { Out("{\"type\":\"system\"}\n{\"type\":\"assistant\",\"usage_report\":{\"rate_limits\":null}}\n{\"type\":\"result\",\"is_error\":false}\n"); return 0; }
    Out(Read(Path.Combine(dir, "usage.txt"), "") + "\n{\"type\":\"result\",\"is_error\":false}\n"); return 0;
  }
}
