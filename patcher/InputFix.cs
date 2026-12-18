using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace SacrificePatcher
{
    public enum InputFixState { NotInstalled, Installed, Outdated, OtherDll }

    /// <summary>
    /// The bundled dinput.dll in the game folder. It carries two fixes (startup crash, widescreen resolutions in the
    /// game's options), each with an on/off switch in the registry. Never touches a dinput.dll from elsewhere.
    /// </summary>
    public static class InputFix
    {
        public const string FileName = "dinput.dll";
        const string Product = "Tyr's Sacrifice Community Patch";
        public const string SettingsPath = @"Software\Tyr\Sacrifice Community Patch";
        public const string InputSwitch = "InputFix";
        public const string OptionsSwitch = "OptionsWidescreen";
        public const string MenuSwitch = "MenuResolution";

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

        /// <summary>A switch the DLL reads at start; a missing value means on.</summary>
        public static bool GetSwitch(string name)
        {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
            using (var k = root.OpenSubKey(SettingsPath))
                return !(k?.GetValue(name) is int v) || v != 0;
        }

        public static void SetSwitch(string name, bool on)
        {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
            using (var k = root.CreateSubKey(SettingsPath))
                k.SetValue(name, on ? 1 : 0, RegistryValueKind.DWord);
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

        /// <summary>State of one of the DLL's fixes, for display.</summary>
        public static string Describe(InputFixState s, string switchName)
        {
            switch (s)
            {
                case InputFixState.Installed: return GetSwitch(switchName) ? "installed" : "not installed";
                case InputFixState.Outdated: return GetSwitch(switchName) ? "older version installed" : "not installed";
                case InputFixState.OtherDll: return "another dinput.dll is in the game folder, left alone";
                default: return "not installed";
            }
        }

        public static bool IsOn(InputFixState s, string switchName) =>
            (s == InputFixState.Installed || s == InputFixState.Outdated) && GetSwitch(switchName);
    }
}
