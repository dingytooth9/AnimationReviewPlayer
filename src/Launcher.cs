// Animation Review Player.exe: opens the app page in its own Edge (or Chrome) window.
//   no arguments      the player
//   a video or image  plays that file
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class Launcher
{
    const string Name = "Animation Review Player";

    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            string here = AppDomain.CurrentDomain.BaseDirectory;
            string page = Path.Combine(here, "index.html");
            string browser = FindBrowser();
            if (!File.Exists(page)) { Tell("The file index.html is missing. Please install the app again."); return; }
            if (browser == null) { Tell("Microsoft Edge or Google Chrome is needed to run this app."); return; }

            // A "data" folder beside the program makes it portable; otherwise notes live in the user's profile.
            string data = Path.Combine(here, "data");
            if (!Directory.Exists(data))
                data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name, "Data");
            Directory.CreateDirectory(data);
            ClearDownloads(data);

            string url = new Uri(page).AbsoluteUri + "#player";
            if (args.Length > 0 && File.Exists(args[0]))
                url += "&open=" + Uri.EscapeDataString(new Uri(Path.GetFullPath(args[0])).AbsoluteUri);

            // File access lets the page read the video it was asked to open. The page's own policy blocks all network use.
            string line = "--app=" + url + " \"--user-data-dir=" + data + "\" --no-first-run --no-default-browser-check --disable-sync"
                + " --disable-component-update --disable-background-networking"   // or the browser downloads over 250 MB of its own extras
                + " --allow-file-access-from-files --autoplay-policy=no-user-gesture-required";
            string extra = Environment.GetEnvironmentVariable("ARP_EXTRA_FLAGS");   // used by automated tests
            if (!string.IsNullOrEmpty(extra)) line += " " + extra;
            Process.Start(new ProcessStartInfo(browser, line) { UseShellExecute = false });
            KeepIconSharp();
        }
        catch (Exception e) { Tell("The app could not start: " + e.Message); }
    }

    // Extras the browser downloaded for itself before this app told it not to, and its usage logs. Notes, drawings and clips
    // are in "Default", which is never touched. Only names on this list are removed, and only while no window is open.
    static readonly string[] Downloads = { "component_crx_cache", "extensions_crx_cache", "ProvenanceData", "ProvenanceDataTensors", "ProvenanceDataAllowList",
        "BrowserMetrics", "Edge Wallet", "Edge Shopping", "Edge Entity Extraction", "Edge Sidebar", "Edge Signal Triggers", "Edge Notifications", "Edge3pSerp",
        "EdgeLanguageDetectionModel", "EdgeOptimizationGuideModelsManifest", "EdgeArbitration", "EdgeSODALanguagePacks", "Speech Recognition", "Subresource Filter",
        "hyphen-data", "Typosquatting", "ZxcvbnData", "Trust Protection Lists", "Domain Actions", "Well Known Domains", "EADPData Component", "WorkspacesNavigationComponent" };
    static void ClearDownloads(string data)
    {
        try { string lockfile = Path.Combine(data, "lockfile"); if (File.Exists(lockfile)) using (File.Open(lockfile, FileMode.Open, FileAccess.Read, FileShare.None)) { } }
        catch (Exception) { return; }   // a window is open
        foreach (string name in Downloads)
            try { string d = Path.Combine(data, name); if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception) { }   // only wasted space; try again next time
    }

    static string FindBrowser()
    {
        string[] roots = { Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("ProgramW6432"),
            Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) };
        foreach (string app in new[] { @"Microsoft\Edge\Application\msedge.exe", @"Google\Chrome\Application\chrome.exe" })
            foreach (string root in roots)
                if (!string.IsNullOrEmpty(root) && File.Exists(Path.Combine(root, app))) return Path.Combine(root, app);
        return null;
    }

    // The browser gives its window a tiny icon that Windows then stretches on the taskbar. This puts the full-size one on
    // instead. The icon only lasts while the program that loaded it runs, so one launcher stays until the last window closes.
    static void KeepIconSharp()
    {
        bool first; using (new Mutex(true, "AnimationReviewPlayer.Icon", out first))
        {
            if (!first) return;   // the launcher already running looks after every window
            SetProcessDPIAware();
            IntPtr self = GetModuleHandle(null), small = LoadImage(self, (IntPtr)32512, 1, GetSystemMetrics(49), GetSystemMetrics(50), 0), big = LoadImage(self, (IntPtr)32512, 1, GetSystemMetrics(11), GetSystemMetrics(12), 0);
            if (small == IntPtr.Zero || big == IntPtr.Zero) return;
            for (DateTime end = DateTime.UtcNow.AddSeconds(20); DateTime.UtcNow < end; Thread.Sleep(400))
            {
                bool any = false;
                EnumWindows((h, l) =>
                {
                    StringBuilder t = new StringBuilder(80); GetWindowText(h, t, 80); if (t.ToString() != Name) return true;
                    GetClassName(h, t, 80); if (!t.ToString().StartsWith("Chrome_WidgetWin")) return true;
                    any = true; SetIcon(h, 0, small); SetIcon(h, 1, big); return true;
                }, IntPtr.Zero);
                if (any) end = DateTime.UtcNow.AddSeconds(2);
            }
        }
    }
    static void SetIcon(IntPtr h, int kind, IntPtr icon)
    {
        IntPtr now; if (SendMessageTimeout(h, 0x7F, (IntPtr)kind, IntPtr.Zero, 2, 200, out now) != IntPtr.Zero && now != icon) SendMessageTimeout(h, 0x80, (IntPtr)kind, icon, 2, 200, out now);
    }
    delegate bool EachWindow(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EachWindow f, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr module, IntPtr id, uint type, int w, int h, uint flags);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int flags, int ms, out IntPtr result);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);

    static void Tell(string text) { MessageBox.Show(text, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
}
