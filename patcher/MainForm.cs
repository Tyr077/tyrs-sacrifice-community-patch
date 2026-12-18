using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SacrificePatcher
{
    public class MainForm : Form
    {
        readonly TextBox folderBox = new TextBox { ReadOnly = true };
        readonly Button browseBtn = new Button { Text = "Browse...", AutoSize = true };
        readonly CheckBox inputBox = new CheckBox { Text = "Startup crash fix", AutoSize = true, Checked = true };
        readonly Label inputState = State();
        readonly CheckBox optionsBox = new CheckBox { Text = "Widescreen resolutions in the game's options", AutoSize = true, Checked = true };
        readonly Label optionsState = State();
        readonly CheckBox menuBox = new CheckBox { Text = "Menus at the game's resolution", AutoSize = true, Checked = true };
        readonly Label menuState = State();
        readonly CheckBox colourBox = new CheckBox { Text = "32-bit colour", AutoSize = true, Checked = true };
        readonly Label colourState = State();
        readonly CheckBox wideBox = new CheckBox { Text = "Widescreen culling fix", AutoSize = true, Checked = true };
        readonly Label wideState = State();
        readonly CheckBox promptBox = new CheckBox { Text = "Skip the driver prompt", AutoSize = true, Checked = true };
        readonly Label promptState = State();
        readonly CheckBox resBox = new CheckBox { Text = "Set the game's resolution to", AutoSize = true, Checked = true };
        readonly NumericUpDown widthBox = new NumericUpDown { Minimum = 640, Maximum = 16384, Width = 70 };
        readonly NumericUpDown heightBox = new NumericUpDown { Minimum = 480, Maximum = 16384, Width = 70 };
        readonly Label resState = State();
        readonly ComboBox scaleBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 70 };
        readonly Label scaleLabel = new Label { Text = "UI scale", AutoSize = true, Margin = new Padding(12, 6, 3, 0) };
        readonly Button applyBtn = new Button { Text = "Apply selection", AutoSize = true };
        readonly Button revertBtn = new Button { Text = "Revert to original", AutoSize = true };
        readonly Label status = new Label { AutoSize = true, MaximumSize = new Size(520, 0) };
        string gameDir;

        public MainForm()
        {
            Text = "Tyr's Sacrifice Community Patch " + Application.ProductVersion.Split('+')[0];
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);

            var b = Screen.PrimaryScreen.Bounds;
            widthBox.Value = Math.Max(640, Math.Min(16384, b.Width));
            heightBox.Value = Math.Max(480, Math.Min(16384, b.Height));

            var layout = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill };
            layout.Controls.Add(new Label { Text = "Game folder:", AutoSize = true });
            folderBox.Width = 420;
            layout.Controls.Add(Row(folderBox, browseBtn));
            layout.Controls.Add(Spacer());
            layout.Controls.Add(Row(inputBox, inputState));
            layout.Controls.Add(Hint("Stops the crash a few seconds after starting the game on PCs with certain input devices."));
            layout.Controls.Add(Row(optionsBox, optionsState));
            layout.Controls.Add(Hint("The game's options list widescreen resolutions too, not only 4:3 and 5:4."));
            layout.Controls.Add(Row(menuBox, menuState));
            layout.Controls.Add(Hint("The main menu opens at your resolution, so loading a game no longer switches the screen."));
            layout.Controls.Add(Row(colourBox, colourState));
            layout.Controls.Add(Hint("32-bit screen modes work instead of falling back to 16-bit."));
            layout.Controls.Add(Row(wideBox, wideState));
            layout.Controls.Add(Hint("Units and scenery no longer disappear while still on screen at widescreen resolutions."));
            layout.Controls.Add(Row(promptBox, promptState));
            layout.Controls.Add(Hint("The game starts without asking for a Direct3D driver each time. Untick to get the prompt back."));
            layout.Controls.Add(Row(resBox, widthBox, new Label { Text = "x", AutoSize = true, Margin = new Padding(0, 6, 0, 0) }, heightBox, scaleLabel, scaleBox, resState));
            layout.Controls.Add(Hint("Starts at your desktop size. UI scale makes the menus, HUD and text bigger: the game runs at a lower resolution, stretched to the screen, with the 3D still drawn at full resolution."));
            layout.Controls.Add(Spacer());
            layout.Controls.Add(Row(applyBtn, revertBtn));
            layout.Controls.Add(status);
            Controls.Add(layout);

            browseBtn.Click += (s, e) => Browse();
            applyBtn.Click += (s, e) => Run(() => Installer.Apply(gameDir, new Selection
            {
                InputFix = inputBox.Checked,
                OptionsWidescreen = optionsBox.Checked,
                MenuResolution = menuBox.Checked,
                Colour32 = colourBox.Checked,
                Widescreen = wideBox.Checked,
                SkipPrompt = promptBox.Checked,
                Resolution = resBox.Checked ? Tuple.Create((int)widthBox.Value, (int)heightBox.Value) : null,
                UiScale = (int)scaleBox.SelectedItem
            }));
            revertBtn.Click += (s, e) => Run(() => Installer.Revert(gameDir));

            foreach (var c in UiScale.Choices) scaleBox.Items.Add(c);
            scaleBox.Format += (s, e) => e.Value = e.ListItem + "%";
            scaleBox.SelectedItem = 100;
            resBox.CheckedChanged += (s, e) => scaleBox.Enabled = resBox.Checked && gameDir != null && UiScale.Available(gameDir);

            SetFolder(GameLocator.Find());
        }

        static Label State() => new Label { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 4, 3, 0) };

        static FlowLayoutPanel Row(params Control[] cs)
        {
            var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            p.Controls.AddRange(cs);
            return p;
        }

        static Label Hint(string t) => new Label { Text = t, AutoSize = true, MaximumSize = new Size(520, 0), Margin = new Padding(20, 0, 0, 8), ForeColor = SystemColors.GrayText };
        static Label Spacer() => new Label { Height = 6, AutoSize = false };

        void Browse()
        {
            using (var d = new FolderBrowserDialog { Description = "Choose the Sacrifice game folder (the one with Sacrifice.exe)" })
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    if (GameLocator.IsGameFolder(d.SelectedPath)) SetFolder(d.SelectedPath);
                    else MessageBox.Show(this, "That folder has no Sacrifice.exe and 3d_d3d.dll.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
        }

        void SetFolder(string dir)
        {
            gameDir = GameLocator.IsGameFolder(dir) ? dir : null;
            folderBox.Text = gameDir ?? "Not found - click Browse";
            applyBtn.Enabled = revertBtn.Enabled = gameDir != null;
            Refresh_();
        }

        void Refresh_()
        {
            foreach (var l in new[] { inputState, optionsState, menuState, colourState, wideState, promptState, resState }) l.Text = "";
            if (gameDir == null) return;
            try
            {
                var ist = InputFix.GetState(gameDir);
                bool other = ist == InputFixState.OtherDll;
                inputState.Text = "(" + InputFix.Describe(ist, InputFix.InputSwitch) + ")";
                optionsState.Text = "(" + InputFix.Describe(ist, InputFix.OptionsSwitch) + ")";
                menuState.Text = "(" + InputFix.Describe(ist, InputFix.MenuSwitch) + ")";
                inputBox.Enabled = optionsBox.Enabled = menuBox.Enabled = !other;
                if (other) inputBox.Checked = optionsBox.Checked = menuBox.Checked = false;

                var patches = Installer.RendererPatches;
                var bytes = File.ReadAllBytes(Path.Combine(gameDir, Installer.RendererFile));
                bool supported = PatchEngine.IsSupportedBuild(bytes, patches);
                foreach (var pair in new[] { Tuple.Create("widescreen-culling", wideBox, wideState), Tuple.Create("skip-driver-prompt", promptBox, promptState), Tuple.Create("32bit-colour", colourBox, colourState) })
                {
                    var p = patches.First(x => x.id == pair.Item1);
                    pair.Item3.Text = supported ? (PatchEngine.GetState(bytes, p).IsApplied() ? "(installed)" : "(not installed)") : "(unknown " + Installer.RendererFile + ", can't patch)";
                    pair.Item2.Enabled = supported;
                    if (!supported) pair.Item2.Checked = false;
                }
                bool scaling = UiScale.Available(gameDir);
                int cur = scaling ? UiScale.Current(gameDir) : 100;
                if (UiScale.Choices.Contains(cur)) scaleBox.SelectedItem = cur;
                scaleBox.Enabled = scaling && resBox.Checked;
                resState.Text = "(now " + Resolution.Format(Resolution.Current()) + (cur != 100 ? ", UI scale " + cur + "%" : "") + ")";
            }
            catch (Exception ex) { status.Text = ex.Message; }
        }

        void Run(Func<string> action)
        {
            try { status.ForeColor = SystemColors.ControlText; status.Text = action(); }
            catch (Exception ex) { status.ForeColor = Color.DarkRed; status.Text = ex.Message; }
            Refresh_();
        }
    }
}
