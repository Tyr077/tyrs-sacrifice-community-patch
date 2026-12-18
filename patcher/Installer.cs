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
        public bool OptionsWidescreen = true;
        public bool Widescreen = true;
        public bool SkipPrompt = true;
        // null: leave the game's resolution alone.
        public Tuple<int, int> Resolution;

        public bool Wants(PatchDoc p) => p.id == "widescreen-culling" ? Widescreen : p.id == "skip-driver-prompt" ? SkipPrompt : false;
    }

    /// <summary>The steps shared by the window and the command line.</summary>
    public static class Installer
    {
        public const string RendererFile = "3d_d3d.dll";

        public static List<PatchDoc> RendererPatches => PatchEngine.LoadEmbedded().Where(p => p.file == RendererFile).ToList();

        public static string Status(string gameDir)
        {
            var lines = new List<string>();
            lines.Add("Game folder: " + gameDir);
            var ist = InputFix.GetState(gameDir);
            lines.Add("Startup crash fix (dinput.dll): " + InputFix.Describe(ist, InputFix.InputSwitch));
            lines.Add("Widescreen resolutions in the game's options (dinput.dll): " + InputFix.Describe(ist, InputFix.OptionsSwitch));
            var patches = RendererPatches;
            var bytes = File.ReadAllBytes(Path.Combine(gameDir, RendererFile));
            lines.Add(RendererFile + " SHA256: " + PatchEngine.Sha256(bytes));
            lines.Add(RendererFile + ": " + (PatchEngine.IsSupportedBuild(bytes, patches) ? "supported" : "UNKNOWN - not the version these patches were made for"));
            foreach (var p in patches) lines.Add(p.DisplayName + ": " + PatchEngine.GetState(bytes, p));
            lines.Add("Game resolution: " + Resolution.Format(Resolution.Current()));
            return string.Join(Environment.NewLine, lines);
        }

        public static string Apply(string gameDir, Selection sel)
        {
            if (GameLocator.IsGameRunning(gameDir)) throw new InvalidOperationException("Sacrifice is running. Close it first.");

            // Check everything before changing anything.
            var patches = RendererPatches;
            var path = Path.Combine(gameDir, RendererFile);
            var file = File.ReadAllBytes(path);
            bool supported = PatchEngine.IsSupportedBuild(file, patches);
            if (!supported && patches.Any(sel.Wants))
                throw new InvalidOperationException(RendererFile + " is not the version these patches were made for. Nothing was changed.");
            if (sel.Resolution != null && (sel.Resolution.Item1 < 640 || sel.Resolution.Item2 < 480 || sel.Resolution.Item1 > 16384 || sel.Resolution.Item2 > 16384))
                throw new ArgumentException("Resolution out of range. Nothing was changed.");
            var dllState = InputFix.GetState(gameDir);

            var done = new List<string>();
            bool wantDll = sel.InputFix || sel.OptionsWidescreen;
            if (wantDll && dllState == InputFixState.OtherDll) done.Add("dinput.dll fixes skipped: another dinput.dll is in the game folder");
            else if (wantDll)
            {
                InputFix.SetSwitch(InputFix.InputSwitch, sel.InputFix);
                InputFix.SetSwitch(InputFix.OptionsSwitch, sel.OptionsWidescreen);
                InputFix.Install(gameDir);
                done.Add("startup crash fix " + (sel.InputFix ? "installed" : "off"));
                done.Add("widescreen resolutions in options " + (sel.OptionsWidescreen ? "installed" : "off"));
            }
            else { InputFix.Remove(gameDir); done.Add("dinput.dll removed"); }

            if (supported)
            {
                var result = PatchEngine.WithEdits(file, patches.Where(sel.Wants), apply: true);
                result = PatchEngine.WithEdits(result, patches.Where(p => !sel.Wants(p)), apply: false);
                if (!result.SequenceEqual(file))
                {
                    if (patches.Any(sel.Wants)) PatchEngine.EnsureBackup(path, file);
                    PatchEngine.WriteAtomically(path, result);
                }
                foreach (var p in patches) done.Add(p.name.ToLowerInvariant() + (sel.Wants(p) ? " installed" : " off"));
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
            var patches = RendererPatches;
            var path = Path.Combine(gameDir, RendererFile);
            var file = File.ReadAllBytes(path);
            if (patches.Any(p => PatchEngine.GetState(file, p).IsApplied()) && !PatchEngine.IsSupportedBuild(file, patches))
                throw new InvalidOperationException(RendererFile + " is not the version these patches were made for. Nothing was changed.");
            var ist = InputFix.GetState(gameDir);
            InputFix.Remove(gameDir);
            var result = PatchEngine.WithEdits(file, patches, apply: false);
            if (!result.SequenceEqual(file)) PatchEngine.WriteAtomically(path, result);
            var orig = Resolution.Original();
            Resolution.Restore();
            return "Reverted: " + (ist == InputFixState.OtherDll ? "dinput.dll from elsewhere left alone, " : "dinput.dll removed, ") + RendererFile + " restored"
                + (orig != null ? ", resolution back to " + Resolution.Format(orig) : "") + ".";
        }
    }
}
