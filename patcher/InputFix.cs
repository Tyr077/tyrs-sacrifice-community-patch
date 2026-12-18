using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace SacrificePatcher
{
    public enum InputFixState { NotInstalled, Installed, Outdated, OtherDll }

    /// <summary>Installs or removes the bundled dinput.dll in the game folder. Never touches a dinput.dll from elsewhere.</summary>
    public static class InputFix
    {
        public const string FileName = "dinput.dll";
        const string Product = "Tyr's Sacrifice Community Patch";

        public static byte[] Embedded()
        {
            var asm = typeof(InputFix).Assembly;
            var name = asm.GetManifestResourceNames().First(n => n.Equals(FileName, StringComparison.OrdinalIgnoreCase));
            using (var s = asm.GetManifestResourceStream(name))
            using (var ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
        }

        public static string PathIn(string gameDir) => Path.Combine(gameDir, FileName);

        public static InputFixState GetState(string gameDir)
        {
            var p = PathIn(gameDir);
            if (!File.Exists(p)) return InputFixState.NotInstalled;
            if (File.ReadAllBytes(p).SequenceEqual(Embedded())) return InputFixState.Installed;
            return IsOurs(p) ? InputFixState.Outdated : InputFixState.OtherDll;
        }

        static bool IsOurs(string path)
        {
            try { return FileVersionInfo.GetVersionInfo(path).ProductName == Product; } catch { return false; }
        }

        public static void Install(string gameDir)
        {
            var st = GetState(gameDir);
            if (st == InputFixState.Installed) return;
            if (st == InputFixState.OtherDll) throw new InvalidOperationException("The game folder already has a dinput.dll from somewhere else. Remove it first if you want this fix.");
            PatchEngine.WriteAtomically(PathIn(gameDir), Embedded());
        }

        public static void Remove(string gameDir)
        {
            var st = GetState(gameDir);
            if (st == InputFixState.Installed || st == InputFixState.Outdated) File.Delete(PathIn(gameDir));
        }

        public static string Describe(InputFixState s)
        {
            switch (s)
            {
                case InputFixState.Installed: return "installed";
                case InputFixState.Outdated: return "older version installed";
                case InputFixState.OtherDll: return "another dinput.dll is in the game folder, left alone";
                default: return "not installed";
            }
        }
    }
}
