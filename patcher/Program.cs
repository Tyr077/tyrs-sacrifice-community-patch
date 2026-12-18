using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SacrificePatcher
{
    static class Program
    {
        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);
        const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0].StartsWith("--")) return Cli(args);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        // Command-line mode for scripting and testing:
        //   TyrsSacrificePatch.exe --status [game folder]
        //   TyrsSacrificePatch.exe --apply [game folder] [--no-input-fix] [--no-options-widescreen] [--no-menu-resolution] [--no-widescreen] [--no-skip-prompt] [--no-32bit]
        //                          [--resolution WxH | --desktop-resolution] [--ui-scale 100|150|200]
        //   TyrsSacrificePatch.exe --revert [game folder]
        static int Cli(string[] args)
        {
            AttachConsole(ATTACH_PARENT_PROCESS);
            var stdout = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
            try
            {
                var cmd = args[0].ToLowerInvariant();
                var flags = args.Skip(1).ToList();
                var resIdx = flags.FindIndex(a => a.Equals("--resolution", StringComparison.OrdinalIgnoreCase));
                string resArg = resIdx >= 0 && resIdx + 1 < flags.Count ? flags[resIdx + 1] : null;
                var scaleIdx = flags.FindIndex(a => a.Equals("--ui-scale", StringComparison.OrdinalIgnoreCase));
                string scaleArg = scaleIdx >= 0 && scaleIdx + 1 < flags.Count ? flags[scaleIdx + 1].TrimEnd('%') : null;
                var dir = flags.Where((a, i) => !a.StartsWith("--") && !(resIdx >= 0 && i == resIdx + 1) && !(scaleIdx >= 0 && i == scaleIdx + 1)).FirstOrDefault() ?? GameLocator.Find();
                if (!GameLocator.IsGameFolder(dir)) { stdout.WriteLine("Sacrifice not found. Pass the game folder as the second argument."); return 2; }
                bool Has(string f) => flags.Any(a => a.Equals(f, StringComparison.OrdinalIgnoreCase));

                stdout.WriteLine(Installer.Status(dir));
                if (cmd == "--status") return 0;
                if (cmd == "--revert") { stdout.WriteLine(Installer.Revert(dir)); return 0; }
                if (cmd != "--apply") { stdout.WriteLine("Usage: TyrsSacrificePatch.exe --status|--apply [--no-input-fix] [--no-options-widescreen] [--no-menu-resolution] [--no-widescreen] [--no-skip-prompt] [--no-32bit] [--resolution WxH|--desktop-resolution] [--ui-scale 100|150|200]|--revert [game folder]"); return 1; }

                var sel = new Selection { InputFix = !Has("--no-input-fix"), OptionsWidescreen = !Has("--no-options-widescreen"), MenuResolution = !Has("--no-menu-resolution"), Colour32 = !Has("--no-32bit"), Widescreen = !Has("--no-widescreen"), SkipPrompt = !Has("--no-skip-prompt") };
                if (resArg != null)
                {
                    sel.Resolution = Resolution.Parse(resArg);
                    if (sel.Resolution == null) { stdout.WriteLine("Resolution must look like 1920x1080."); return 1; }
                }
                else if (Has("--desktop-resolution"))
                {
                    var b = Screen.PrimaryScreen.Bounds;
                    sel.Resolution = Tuple.Create(b.Width, b.Height);
                }
                if (scaleArg != null)
                {
                    int sc;
                    if (!int.TryParse(scaleArg, out sc)) { stdout.WriteLine("UI scale must be 100, 150 or 200."); return 1; }
                    if (sel.Resolution == null) { stdout.WriteLine("--ui-scale needs --resolution or --desktop-resolution."); return 1; }
                    sel.UiScale = sc;
                }
                stdout.WriteLine(Installer.Apply(dir, sel));
                return 0;
            }
            catch (Exception ex) { stdout.WriteLine("Error: " + ex.Message); return 5; }
        }
    }
}
