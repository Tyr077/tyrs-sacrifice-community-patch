using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SacrificePatcher
{
    /// <summary>Finds the Sacrifice game folder through the game's registry key and Steam's library folders.</summary>
    public static class GameLocator
    {
        public const string ExeName = "Sacrifice.exe";

        public static bool IsGameFolder(string dir) =>
            !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, ExeName)) && File.Exists(Path.Combine(dir, "3d_d3d.dll"));

        public static string Find()
        {
            try
            {
                using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
                using (var k = hklm.OpenSubKey(@"SOFTWARE\Shiny Entertainment\Sacrifice"))
                {
                    var dir = k?.GetValue("InstallDir") as string;
                    if (IsGameFolder(dir)) return dir;
                }
            }
            catch { }
            foreach (var lib in SteamLibraries())
            {
                var p = Path.Combine(lib, @"steamapps\common\Sacrifice");
                if (IsGameFolder(p)) return p;
            }
            return null;
        }

        public static IEnumerable<string> SteamLibraries()
        {
            var roots = new List<string>();
            foreach (var s in new[] {
                RegRead(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath"),
                RegRead(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                RegRead(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath"),
                @"C:\Program Files (x86)\Steam" })
                if (!string.IsNullOrEmpty(s)) roots.Add(s.Replace('/', '\\'));

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var root in roots)
            {
                if (seen.Add(root)) yield return root;
                var vdf = Path.Combine(root, @"steamapps\libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                string text; try { text = File.ReadAllText(vdf); } catch { continue; }
                foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                {
                    var lib = m.Groups[1].Value.Replace(@"\\", @"\");
                    if (seen.Add(lib)) yield return lib;
                }
            }
        }

        static string RegRead(string key, string value)
        {
            try { return Registry.GetValue(key, value, null) as string; } catch { return null; }
        }

        /// <summary>True if Sacrifice.exe from this folder is running (or a running copy can't be checked).</summary>
        public static bool IsGameRunning(string gameDir)
        {
            var target = Path.GetFullPath(Path.Combine(gameDir, ExeName));
            foreach (var p in Process.GetProcessesByName("Sacrifice"))
            {
                try
                {
                    if (string.Equals(Path.GetFullPath(p.MainModule.FileName), target, StringComparison.OrdinalIgnoreCase)) return true;
                }
                catch { return true; }
            }
            return false;
        }
    }
}
