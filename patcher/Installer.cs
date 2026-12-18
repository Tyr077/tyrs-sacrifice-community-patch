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
        public bool MenuResolution = true;
        public bool Colour32 = true;
        public bool Widescreen = true;
        public bool SkipPrompt = true;
        // null: leave the game's resolution and UI scale alone.
        public Tuple<int, int> Resolution;
        // With Resolution: the game runs at Resolution divided by this (percent); 100 = no scaling.
        public int UiScale = 100;

        public bool Wants(PatchDoc p)
        {
            switch (p.id)
            {
                case "widescreen-culling": return Widescreen;
                case "skip-driver-prompt": return SkipPrompt;
                case "32bit-colour": return Colour32;
                default: return false;
            }
        }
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
            lines.Add("Menus at the game's resolution (dinput.dll): " + InputFix.Describe(ist, InputFix.MenuSwitch));
            var patches = RendererPatches;
            var bytes = File.ReadAllBytes(Path.Combine(gameDir, RendererFile));
            lines.Add(RendererFile + " SHA256: " + PatchEngine.Sha256(bytes));
            lines.Add(RendererFile + ": " + (PatchEngine.IsSupportedBuild(bytes, patches) ? "supported" : "UNKNOWN - not the version these patches were made for"));
            foreach (var p in patches) lines.Add(p.DisplayName + ": " + PatchEngine.GetState(bytes, p));
            lines.Add("Game resolution: " + Resolution.Format(Resolution.Current()));
            lines.Add("UI scale: " + (UiScale.Available(gameDir) ? UiScale.Current(gameDir) + "%" : "not available (needs DDrawCompat)"));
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
            if (!UiScale.Choices.Contains(sel.UiScale))
                throw new ArgumentException("UI scale must be one of " + string.Join(", ", UiScale.Choices) + ". Nothing was changed.");
            var dllState = InputFix.GetState(gameDir);

            var done = new List<string>();
            bool wantDll = sel.InputFix || sel.OptionsWidescreen || sel.MenuResolution;
            if (wantDll && dllState == InputFixState.OtherDll) done.Add("dinput.dll fixes skipped: another dinput.dll is in the game folder");
            else if (wantDll)
            {
                InputFix.SetSwitch(InputFix.InputSwitch, sel.InputFix);
                InputFix.SetSwitch(InputFix.OptionsSwitch, sel.OptionsWidescreen);
                InputFix.SetSwitch(InputFix.MenuSwitch, sel.MenuResolution);
                InputFix.Install(gameDir);
                done.Add("startup crash fix " + (sel.InputFix ? "installed" : "off"));
                done.Add("widescreen resolutions in options " + (sel.OptionsWidescreen ? "installed" : "off"));
                done.Add("menus at the game's resolution " + (sel.MenuResolution ? "installed" : "off"));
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
                int scale = sel.UiScale;
                if (scale != 100 && !UiScale.Available(gameDir)) { done.Add("UI scale skipped: needs DDrawCompat (ddraw.dll), which the Steam version includes"); scale = 100; }
                var size = scale == 100 ? sel.Resolution : UiScale.GameSize(sel.Resolution, scale);
                if (!Resolution.HasSavedSettings) done.Add("resolution not set: start Sacrifice once, quit, then apply again");
                else
                {
                    if (UiScale.Available(gameDir)) UiScale.Set(gameDir, scale, size);
                    Resolution.Set(size.Item1, size.Item2);
                    done.Add("resolution set to " + Resolution.Format(size) + (scale != 100 ? " (UI scale " + scale + "% of " + Resolution.Format(sel.Resolution) + ")" : ""));
                }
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
            UiScale.Remove(gameDir);
            var orig = Resolution.Original();
            Resolution.Restore();
            return "Reverted: " + (ist == InputFixState.OtherDll ? "dinput.dll from elsewhere left alone, " : "dinput.dll removed, ") + RendererFile + " restored"
                + (orig != null ? ", resolution back to " + Resolution.Format(orig) : "") + ".";
        }
    }
}
