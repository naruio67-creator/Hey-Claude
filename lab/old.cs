// Test stand-in for the separate meter that was there before, not the real program. As ClaudeMeter.exe it only runs; as unins000.exe it takes its folder away, the way the real uninstaller does.
using System; using System.Diagnostics; using System.IO; using System.Threading;
[assembly: System.Reflection.AssemblyProduct("Claude Meter")]      // this is how the app knows it from other programs of the same name
static class Old {
  static int Main(string[] a) {
    string me = Process.GetCurrentProcess().MainModule.FileName, name = Path.GetFileNameWithoutExtension(me);
    if (name == "ClaudeMeter") { Thread.Sleep(Timeout.Infinite); return 0; }
    if (a.Length > 1 && a[0] == "--remove") { Thread.Sleep(1200); for (int i = 0; i < 40; i++) { try { Directory.Delete(a[1], true); break; } catch (Exception) { Thread.Sleep(250); } } return 0; }
    File.WriteAllText(Path.Combine(Path.GetTempPath(), "lab-old-remover.txt"), string.Join(" ", a));      // which options it was called with
    string copy = Path.Combine(Path.GetTempPath(), "_lab" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".exe"); File.Copy(me, copy); // it works from a copy, so that it can delete itself
    Process.Start(new ProcessStartInfo(copy, "--remove \"" + Path.GetDirectoryName(me) + "\"") { UseShellExecute = false }); return 0;
  }
}
