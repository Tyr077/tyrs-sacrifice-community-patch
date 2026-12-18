using System;
using Microsoft.Win32;

namespace SacrificePatcher
{
    /// <summary>
    /// The game keeps its screen size in the "Resolution" value of its Options key: width and height as the first
    /// two 32-bit numbers. The game writes the key under HKEY_LOCAL_MACHINE; Windows usually redirects that write to
    /// the user's VirtualStore, and the game reads it back from there. This class updates whichever copies exist.
    /// </summary>
    public static class Resolution
    {
        const string LmPath = @"SOFTWARE\Shiny Entertainment\Sacrifice\Options";
        const string VsPath = @"Software\Classes\VirtualStore\MACHINE\SOFTWARE\WOW6432Node\Shiny Entertainment\Sacrifice\Options";
        const string BackupPath = @"Software\Tyr\Sacrifice Community Patch";
        const string Value = "Resolution";

        static RegistryKey Open(bool virtualStore, bool write)
        {
            try
            {
                var root = virtualStore
                    ? RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)
                    : RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
                return root.OpenSubKey(virtualStore ? VsPath : LmPath, write);
            }
            catch { return null; }
        }

        static byte[] Read(bool virtualStore)
        {
            using (var k = Open(virtualStore, false))
            {
                var v = k?.GetValue(Value) as byte[];
                return v != null && v.Length >= 8 ? v : null;
            }
        }

        /// <summary>The size the game will use, or null if the game has not saved one yet.</summary>
        public static Tuple<int, int> Current()
        {
            var v = Read(true) ?? Read(false);
            return v == null ? null : Tuple.Create(BitConverter.ToInt32(v, 0), BitConverter.ToInt32(v, 4));
        }

        public static bool HasSavedSettings => Read(true) != null || Read(false) != null;

        public static void Set(int width, int height)
        {
            if (width < 640 || height < 480 || width > 16384 || height > 16384) throw new ArgumentException("Resolution out of range.");
            if (!HasSavedSettings) throw new InvalidOperationException("The game has not saved its settings yet. Start Sacrifice once, quit, then set the resolution.");
            var cur = Current();
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
            using (var b = root.CreateSubKey(BackupPath))
                if (b.GetValue("OriginalResolution") == null)
                    b.SetValue("OriginalResolution", cur.Item1 + "x" + cur.Item2);
            int written = 0; Exception last = null;
            foreach (var vs in new[] { true, false })
            {
                var v = Read(vs);
                if (v == null) continue;
                try
                {
                    using (var k = Open(vs, true))
                    {
                        if (k == null) throw new UnauthorizedAccessException();
                        var n = (byte[])v.Clone();
                        Array.Copy(BitConverter.GetBytes(width), 0, n, 0, 4);
                        Array.Copy(BitConverter.GetBytes(height), 0, n, 4, 4);
                        k.SetValue(Value, n, RegistryValueKind.Binary);
                        written++;
                    }
                }
                catch (Exception ex) { last = ex; }
            }
            if (written == 0) throw new InvalidOperationException("Could not write the game's settings. Run the patcher as administrator.", last);
        }

        /// <summary>The resolution the game had before the patcher first changed it, if known.</summary>
        public static Tuple<int, int> Original()
        {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
            using (var b = root.OpenSubKey(BackupPath))
                return Parse(b?.GetValue("OriginalResolution") as string);
        }

        public static void Restore()
        {
            var o = Original();
            if (o == null) return;
            Set(o.Item1, o.Item2);
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                root.DeleteSubKeyTree(BackupPath, false);
        }

        public static Tuple<int, int> Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var parts = s.ToLowerInvariant().Split('x');
            int w, h;
            if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out w) && int.TryParse(parts[1].Trim(), out h)) return Tuple.Create(w, h);
            return null;
        }

        public static string Format(Tuple<int, int> r) => r == null ? "not saved yet" : r.Item1 + " x " + r.Item2;
    }
}
