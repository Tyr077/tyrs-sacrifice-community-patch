using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SacrificePatcher
{
    /// <summary>What the player chose. Apply makes the game folder match it.</summary>
    public class Selection
    {
        public bool InputFix = true;
        public bool Widescreen = true;
        // null: leave the game's resolution alone.
        public Tuple<int, int> Resolution;
    }

    /// <summary>The steps shared by the window and the command line.</summary>
    public static class Installer
    {
        public static List<PatchDoc> Patches => PatchEngine.LoadEmbedded();

        public static PatchDoc WidescreenPatch => Patches.First(p => p.id == "widescreen-culling");

        public static string Status(string gameDir)
        {
            var lines = new List<string>();
            lines.Add("Game folder: " + gameDir);
            lines.Add("Startup crash fix (dinput.dll): " + InputFix.Describe(InputFix.GetState(gameDir)));
            var p = WidescreenPatch;
            var path = Path.Combine(gameDir, p.file);
            var bytes = File.ReadAllBytes(path);
            lines.Add(p.file + " SHA256: " + PatchEngine.Sha256(bytes));
            lines.Add(p.file + ": " + (PatchEngine.IsSupportedBuild(bytes, Patches.Where(x => x.file == p.file).ToList()) ? "supported" : "UNKNOWN - not the version this patch was made for"));
            lines.Add(p.DisplayName + ": " + PatchEngine.GetState(bytes, p));
            lines.Add("Game resolution: " + Resolution.Format(Resolution.Current()));
            return string.Join(Environment.NewLine, lines);
        }

        public static string Apply(string gameDir, Selection sel)
        {
            if (GameLocator.IsGameRunning(gameDir)) throw new InvalidOperationException("Sacrifice is running. Close it first.");

            // Check everything before changing anything.
            var p = WidescreenPatch;
            var path = Path.Combine(gameDir, p.file);
            var file = File.ReadAllBytes(path);
            bool supported = PatchEngine.IsSupportedBuild(file, new[] { p });
            if (sel.Widescreen && !supported)
                throw new InvalidOperationException(p.file + " is not the version this patch was made for. Nothing was changed.");
            if (sel.Resolution != null && (sel.Resolution.Item1 < 640 || sel.Resolution.Item2 < 480 || sel.Resolution.Item1 > 16384 || sel.Resolution.Item2 > 16384))
                throw new ArgumentException("Resolution out of range. Nothing was changed.");
            var inputState = InputFix.GetState(gameDir);

            var done = new List<string>();
            if (sel.InputFix && inputState == InputFixState.OtherDll) done.Add("startup crash fix skipped: another dinput.dll is in the game folder");
            else if (sel.InputFix) { InputFix.Install(gameDir); done.Add("startup crash fix installed"); }
            else { InputFix.Remove(gameDir); done.Add("startup crash fix removed"); }

            if (supported)
            {
                var result = PatchEngine.WithEdits(file, new[] { p }, sel.Widescreen);
                if (!result.SequenceEqual(file))
                {
                    if (sel.Widescreen) PatchEngine.EnsureBackup(path, file);
                    PatchEngine.WriteAtomically(path, result);
                }
                done.Add(sel.Widescreen ? "widescreen culling fix installed" : "widescreen culling fix removed");
            }

            if (sel.Resolution != null)
            {
                if (!Resolution.HasSavedSettings) done.Add("resolution not set: start Sacrifice once, quit, then apply again");
                else { Resolution.Set(sel.Resolution.Item1, sel.Resolution.Item2); done.Add("resolution set to " + Resolution.Format(sel.Resolution)); }
            }
            return "Done: " + string.Join(", ", done) + ".";
        }

        public static string Revert(string gameDir)
        {
            if (GameLocator.IsGameRunning(gameDir)) throw new InvalidOperationException("Sacrifice is running. Close it first.");
            var ist = InputFix.GetState(gameDir);
            InputFix.Remove(gameDir);
            var p = WidescreenPatch;
            var path = Path.Combine(gameDir, p.file);
            var file = File.ReadAllBytes(path);
            if (PatchEngine.GetState(file, p).IsApplied())
            {
                if (!PatchEngine.IsSupportedBuild(file, new[] { p }))
                    throw new InvalidOperationException(p.file + " is not the version this patch was made for. Nothing was changed in it.");
                PatchEngine.WriteAtomically(path, PatchEngine.WithEdits(file, new[] { p }, apply: false));
            }
            var orig = Resolution.Original();
            Resolution.Restore();
            return "Reverted: " + (ist == InputFixState.OtherDll ? "dinput.dll from elsewhere left alone, " : "dinput.dll removed, ") + p.file + " restored" + (orig != null ? ", resolution back to " + Resolution.Format(orig) : "") + ".";
        }
    }
}
