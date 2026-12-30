// Animation Review Player.exe: opens the app page in its own Edge (or Chrome) window.
//   no arguments      the player
//   a video or image  plays that file
using System;
using System.Diagnostics;
using System.IO;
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

            string url = new Uri(page).AbsoluteUri + "#player";
            if (args.Length > 0 && File.Exists(args[0]))
                url += "&open=" + Uri.EscapeDataString(new Uri(Path.GetFullPath(args[0])).AbsoluteUri);

            // File access lets the page read the video it was asked to open. The page's own policy blocks all network use.
            string line = "--app=" + url + " \"--user-data-dir=" + data + "\" --no-first-run --no-default-browser-check --disable-sync"
                + " --allow-file-access-from-files --autoplay-policy=no-user-gesture-required";
            string extra = Environment.GetEnvironmentVariable("ARP_EXTRA_FLAGS");   // used by automated tests
            if (!string.IsNullOrEmpty(extra)) line += " " + extra;
            Process.Start(new ProcessStartInfo(browser, line) { UseShellExecute = false });
        }
        catch (Exception e) { Tell("The app could not start: " + e.Message); }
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

    static void Tell(string text) { MessageBox.Show(text, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
}
