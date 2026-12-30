// Setup for Animation Review Player. Installs for the current user only, so no administrator rights are needed.
// The same program is the uninstaller when it is started as Uninstall.exe or with /uninstall.
//   /S               no windows
//   /desktop         with /S: also add a desktop shortcut
//   /dir=PATH        install somewhere else
//   /import=PATH     copy notes from the "data" folder of an older copy (skipped if notes already exist)
//   /removedata      with /uninstall /S: also delete notes and stored clips
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup
{
    const string Name = "Animation Review Player", Exe = Name + ".exe", Key = "AnimationReviewPlayer";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Key, OpenWithKey = @"Software\Classes\Applications\" + Exe;
    static readonly string[] Files = { Exe, "index.html" };
    // The version is in the icon's name because Windows keeps showing its saved copy of a picture whose name has not changed.
    static readonly string IconFile = "icon-" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + ".ico";
    static string[] Icons(string dir) { return !Directory.Exists(dir) ? new string[0] : Directory.GetFiles(dir, "icon-*.ico").Concat(new[] { Path.Combine(dir, "icon.ico"), Path.Combine(dir, "app.ico") }).ToArray(); }
    static readonly string[] Types = { ".mp4", ".mov", ".m4v", ".webm", ".mkv", ".png", ".jpg", ".jpeg", ".webp", ".gif" };
    static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
    static string Data { get { return Path.Combine(Local, Name, "Data"); } }
    static string StartLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"); } }
    static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"); } }
    static bool quiet;

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        quiet = Has(args, "/S");
        try
        {
            string self = Assembly.GetExecutingAssembly().Location;
            if (Has(args, "/uninstall") || Path.GetFileName(self).Equals("Uninstall.exe", StringComparison.OrdinalIgnoreCase)) return Uninstall(args, self);
            string dir = Value(args, "/dir=") ?? Path.Combine(Local, "Programs", Name), import = Value(args, "/import=");
            if (quiet) { Install(dir, import, Has(args, "/desktop")); return 0; }
            Application.Run(new Window(dir, import)); return 0;
        }
        catch (Exception e) { return Fail(e); }
    }
    static bool Has(string[] a, string f) { return a.Any(x => x.Equals(f, StringComparison.OrdinalIgnoreCase)); }
    static string Value(string[] a, string p) { string v = a.FirstOrDefault(x => x.StartsWith(p, StringComparison.OrdinalIgnoreCase)); return v == null ? null : v.Substring(p.Length).Trim('"'); }
    static int Fail(Exception e) { if (quiet) Console.Error.WriteLine(e.Message); else MessageBox.Show(e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }

    static void Install(string dir, string import, bool desktop)
    {
        dir = Path.GetFullPath(dir);
        if (import != null) Import(Path.GetFullPath(import));
        Directory.CreateDirectory(dir);
        foreach (string f in Files)
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(f)) using (FileStream o = Create(Path.Combine(dir, f))) s.CopyTo(o);
        string self = Assembly.GetExecutingAssembly().Location, un = Path.Combine(dir, "Uninstall.exe"), exe = Path.Combine(dir, Exe), icon = Path.Combine(dir, IconFile);
        if (File.Exists(un)) foreach (string old in Icons(dir)) File.Delete(old);
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico")) using (FileStream o = Create(icon)) s.CopyTo(o);
        File.Copy(self, un, true);
        Shortcut(StartLink, exe, dir, icon);
        if (desktop) Shortcut(DesktopLink, exe, dir, icon);

        // Adds the app to Explorer's "Open with" list. It does not take over any file type.
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(OpenWithKey))
        {
            k.SetValue("FriendlyAppName", Name);
            using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
            using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", icon);
            using (RegistryKey t = k.CreateSubKey("SupportedTypes")) foreach (string x in Types) t.SetValue(x, "");
        }
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", Name); k.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
            k.SetValue("DisplayIcon", icon); k.SetValue("InstallLocation", dir); k.SetValue("Publisher", Name);
            k.SetValue("UninstallString", "\"" + un + "\""); k.SetValue("QuietUninstallString", "\"" + un + "\" /S");
            k.SetValue("EstimatedSize", (int)(new DirectoryInfo(dir).GetFiles().Sum(f => f.Length) / 1024), RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);   // tell Explorer to redraw the icons
    }

    [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern void SHChangeNotify(int e, uint flags, IntPtr a, IntPtr b);
    static FileStream Create(string file)
    {
        // The program stays running for a moment after its last window closes.
        for (int i = 0; ; i++) try { return File.Create(file); } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; if (i > 30) throw new Exception("Close every " + Name + " window first, then run this again."); Thread.Sleep(150); }
    }

    static void Import(string from)
    {
        if (!Directory.Exists(from)) throw new Exception("The folder to import notes from was not found:\n" + from);
        if (!Directory.Exists(Path.Combine(from, @"Default\IndexedDB"))) throw new Exception("No notes were found in:\n" + from + "\n\nChoose the folder named \"data\" inside the older copy.");
        if (Directory.Exists(Data) && Directory.EnumerateFileSystemEntries(Data).Any()) throw new Exception("Nothing was imported or installed, because this app already has notes and they are never overwritten.");
        if (InUse(from)) throw new Exception("Close every window of the older copy first, then run this again.");
        string part = Data + ".importing"; if (Directory.Exists(part)) Directory.Delete(part, true);
        // Only the notes, drawings, stored clips and preferences; everything else is browser cache that is rebuilt.
        foreach (string sub in new[] { @"Default\IndexedDB", @"Default\Local Storage" })
            if (Directory.Exists(Path.Combine(from, sub))) CopyTree(@"\\?\" + Path.Combine(from, sub), @"\\?\" + Path.Combine(part, sub));
         if (Directory.Exists(Data)) Directory.Delete(Data); Directory.Move(part, Data);
    }
    static bool InUse(string data)
    {
        string f = Path.Combine(data, "lockfile"); if (!File.Exists(f)) return false;
        try { using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) return false; } catch (IOException) { return true; } catch (UnauthorizedAccessException) { return true; }
    }
    static void CopyTree(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string f in Directory.GetFiles(from)) if (Path.GetFileName(f) != "lockfile") File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
        foreach (string d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
    }
    static void Shortcut(string link, string exe, string dir, string icon)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic s = shell.CreateShortcut(link);
        s.TargetPath = exe; s.WorkingDirectory = dir; s.IconLocation = icon; s.Description = "Play, draw on and take notes on animation"; s.Save();
    }

    static int Uninstall(string[] args, string self)
    {
        // Run from a temporary copy, because a running program cannot delete its own folder.
        string dir = Value(args, "/from=");
        if (dir == null)
        {
            string temp = Path.Combine(Path.GetTempPath(), "arp-uninstall-" + Guid.NewGuid().ToString("N") + ".exe"); File.Copy(self, temp);
            Process p = Process.Start(new ProcessStartInfo(temp, "/uninstall " + (quiet ? "/S " : "") + (Has(args, "/removedata") ? "/removedata " : "") + "\"/from=" + Path.GetDirectoryName(self) + "\"") { UseShellExecute = false });
            return 0;
        }
        bool data = Has(args, "/removedata");
        if (!quiet)
        {
            if (MessageBox.Show("Remove " + Name + " from this computer?", Name, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return 0;
            data = Directory.Exists(Data) && MessageBox.Show("Also delete all your notes, drawings and the stored copies of your clips?\n\nThis cannot be undone. Your original videos are not touched.\nChoose No to keep them for later.", Name, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }
        // Only delete the files this program installed, never whatever else is in the folder.
        foreach (string f in Files.Concat(new[] { "Uninstall.exe" }).Concat(Icons(dir)))
            for (int i = 0; ; i++) try { File.Delete(Path.Combine(dir, f)); break; } catch (Exception) { if (i > 40) throw; Thread.Sleep(150); }
        if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        foreach (string l in new[] { StartLink, DesktopLink }) if (File.Exists(l)) File.Delete(l);
        Registry.CurrentUser.DeleteSubKeyTree(OpenWithKey, false); Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        if (data) { if (InUse(Data)) throw new Exception("The app was removed, but your notes were not deleted because a window is still open."); Directory.Delete(Path.GetDirectoryName(Data), true); }
        if (!quiet) MessageBox.Show(Name + " was removed." + (data ? "" : Directory.Exists(Data) ? "\n\nYour notes were kept in:\n" + Data : ""), Name);
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"" + self + "\"") { CreateNoWindow = true, UseShellExecute = false });
        return 0;
    }

    class Window : Form
    {
        public Window(string dir, string import)
        {
            Text = Setup.Name + " Setup"; ClientSize = new Size(460, 214); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 9.5f); AutoScaleMode = AutoScaleMode.Dpi;
            Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            var title = new Label { Text = "Install " + Setup.Name, Font = new Font("Segoe UI Semibold", 14f), Location = new Point(18, 16), AutoSize = true };
            var info = new Label { Text = "Installs for you only. No administrator rights or account needed." + (import != null ? "\nYour notes from the older copy will be brought over." : ""), Location = new Point(20, 54), Size = new Size(420, 44) };
            var desk = new CheckBox { Text = "Add a desktop shortcut", Checked = true, Location = new Point(22, 104), AutoSize = true };
            var run = new CheckBox { Text = "Start it when setup finishes", Checked = true, Location = new Point(22, 130), AutoSize = true };
            var go = new Button { Text = "Install", Location = new Point(256, 170), Size = new Size(92, 30) }; var no = new Button { Text = "Cancel", Location = new Point(354, 170), Size = new Size(92, 30) };
            no.Click += (s, e) => Close(); AcceptButton = go; CancelButton = no;
            go.Click += (s, e) =>
            {
                go.Enabled = false; Cursor = Cursors.WaitCursor;
                try { Install(dir, import, desk.Checked); if (run.Checked) Process.Start(new ProcessStartInfo(Path.Combine(dir, Exe)) { UseShellExecute = false }); else MessageBox.Show(Setup.Name + " is installed. You will find it in the Start menu.", Setup.Name); Close(); }
                catch (Exception x) { Cursor = Cursors.Default; go.Enabled = true; Fail(x); }
            };
            Controls.AddRange(new Control[] { title, info, desk, run, go, no });
        }
    }
}
