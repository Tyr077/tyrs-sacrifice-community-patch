using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace SacrificePatcher
{
    /// <summary>
    /// UI scale through DDrawCompat (the ddraw.dll the Steam version ships): the game runs at the screen size divided by
    /// the scale, DDrawCompat stretches it to the screen and draws the 3D at the screen's full resolution. The patcher
    /// adds a marked block to DDrawCompat.ini and removes only that block again.
    /// </summary>
    public static class UiScale
    {
        public const string IniName = "DDrawCompat.ini";
        const string Begin = "# Tyr's Sacrifice Community Patch: UI scale (begin)";
        const string End = "# Tyr's Sacrifice Community Patch: UI scale (end)";
        public static readonly int[] Choices = { 100, 150, 200 };

        public static string IniPath(string gameDir) => Path.Combine(gameDir, IniName);

        /// <summary>True if the game folder uses DDrawCompat, which the UI scale needs.</summary>
        public static bool Available(string gameDir)
        {
            var dll = Path.Combine(gameDir, "ddraw.dll");
            if (!File.Exists(dll)) return false;
            try { return FileVersionInfo.GetVersionInfo(dll).ProductName == "DDrawCompat"; } catch { return false; }
        }

        /// <summary>The game resolution for a screen size and scale, rounded to even numbers.</summary>
        public static Tuple<int, int> GameSize(Tuple<int, int> screen, int scale)
        {
            int w = (int)Math.Round(screen.Item1 * 100.0 / scale / 2) * 2;
            int h = (int)Math.Round(screen.Item2 * 100.0 / scale / 2) * 2;
            return Tuple.Create(Math.Max(640, w), Math.Max(480, h));
        }

        static List<string> ReadLines(string gameDir)
        {
            var p = IniPath(gameDir);
            return File.Exists(p) ? File.ReadAllLines(p).ToList() : new List<string>();
        }

        /// <summary>The scale currently set by the patcher, 100 if none.</summary>
        public static int Current(string gameDir)
        {
            var lines = ReadLines(gameDir);
            int b = lines.IndexOf(Begin), e = lines.IndexOf(End);
            if (b < 0 || e < b) return 100;
            foreach (var l in lines.Skip(b + 1).Take(e - b - 1))
            {
                int v;
                if (l.StartsWith("# scale ") && int.TryParse(l.Substring(8).TrimEnd('%'), out v)) return v;
            }
            return 100;
        }

        static List<string> WithoutBlock(List<string> lines)
        {
            int b = lines.IndexOf(Begin), e = lines.IndexOf(End);
            if (b < 0 || e < b) return lines.ToList();
            int start = b > 0 && lines[b - 1].Trim() == "" ? b - 1 : b;
            return lines.Take(start).Concat(lines.Skip(e + 1)).ToList();
        }

        /// <summary>Write the lines back; if they match the backup of the original, put the original file back.</summary>
        static void Write(string gameDir, List<string> lines)
        {
            var path = IniPath(gameDir);
            var bak = path + PatchEngine.BackupSuffix;
            if (File.Exists(bak) && File.ReadAllLines(bak).SequenceEqual(lines))
            {
                File.Copy(bak, path, true);
                File.Delete(bak);
                return;
            }
            File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(false));
        }

        /// <summary>Write the block for this scale and game size, or remove it for 100%.</summary>
        public static void Set(string gameDir, int scale, Tuple<int, int> gameSize)
        {
            var path = IniPath(gameDir);
            var lines = ReadLines(gameDir);
            var rest = WithoutBlock(lines);
            if (scale > 100)
            {
                if (File.Exists(path)) PatchEngine.EnsureBackup(path, File.ReadAllBytes(path));
                if (rest.Count > 0 && rest[rest.Count - 1].Trim() != "") rest.Add("");
                rest.Add(Begin);
                rest.Add("# scale " + scale + "%");
                rest.Add("SupportedResolutions = native, 640x480, 800x600, 1024x768, " + gameSize.Item1 + "x" + gameSize.Item2);
                rest.Add("ResolutionScale = display(1)");
                rest.Add(End);
            }
            if (rest.SequenceEqual(lines)) return;
            Write(gameDir, rest);
        }

        public static void Remove(string gameDir)
        {
            var lines = ReadLines(gameDir);
            var rest = WithoutBlock(lines);
            if (rest.SequenceEqual(lines)) return;
            Write(gameDir, rest);
        }
    }
}
