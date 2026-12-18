using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SacrificePatcher
{
    public class MainForm : Form
    {
        readonly TextBox folderBox = new TextBox { ReadOnly = true };
        readonly Button browseBtn = new Button { Text = "Browse...", AutoSize = true };
        readonly CheckBox inputBox = new CheckBox { Text = "Startup crash fix", AutoSize = true, Checked = true };
        readonly Label inputState = new Label { AutoSize = true, ForeColor = SystemColors.GrayText };
        readonly CheckBox wideBox = new CheckBox { Text = "Widescreen culling fix", AutoSize = true, Checked = true };
        readonly Label wideState = new Label { AutoSize = true, ForeColor = SystemColors.GrayText };
        readonly CheckBox resBox = new CheckBox { Text = "Set the game's resolution to", AutoSize = true, Checked = true };
        readonly NumericUpDown widthBox = new NumericUpDown { Minimum = 640, Maximum = 16384, Width = 70 };
        readonly NumericUpDown heightBox = new NumericUpDown { Minimum = 480, Maximum = 16384, Width = 70 };
        readonly Label resState = new Label { AutoSize = true, ForeColor = SystemColors.GrayText };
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
            var folderRow = Row(folderBox, browseBtn); folderBox.Width = 420;
            layout.Controls.Add(folderRow);
            layout.Controls.Add(Spacer());
            layout.Controls.Add(Row(inputBox, inputState));
            layout.Controls.Add(Hint("Stops the crash a few seconds after starting the game on PCs with certain input devices."));
            layout.Controls.Add(Row(wideBox, wideState));
            layout.Controls.Add(Hint("Units and scenery no longer disappear while still on screen at widescreen resolutions."));
            layout.Controls.Add(Row(resBox, widthBox, new Label { Text = "x", AutoSize = true, Margin = new Padding(0, 6, 0, 0) }, heightBox, resState));
            layout.Controls.Add(Hint("Starts at your desktop size. Changing the resolution in the game's options replaces it; set it again here."));
            layout.Controls.Add(Spacer());
            layout.Controls.Add(Row(applyBtn, revertBtn));
            layout.Controls.Add(status);
            Controls.Add(layout);

            browseBtn.Click += (s, e) => Browse();
            applyBtn.Click += (s, e) => Run(() => Installer.Apply(gameDir, new Selection
            {
                InputFix = inputBox.Checked,
                Widescreen = wideBox.Checked,
                Resolution = resBox.Checked ? Tuple.Create((int)widthBox.Value, (int)heightBox.Value) : null
            }));
            revertBtn.Click += (s, e) => Run(() => Installer.Revert(gameDir));

            SetFolder(GameLocator.Find());
        }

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
            if (gameDir == null) { inputState.Text = wideState.Text = resState.Text = ""; return; }
            try
            {
                var ist = InputFix.GetState(gameDir);
                inputState.Text = "(" + InputFix.Describe(ist) + ")";
                inputBox.Checked = ist != InputFixState.OtherDll;
                inputBox.Enabled = ist != InputFixState.OtherDll;
                var p = Installer.WidescreenPatch;
                var bytes = File.ReadAllBytes(Path.Combine(gameDir, p.file));
                bool supported = PatchEngine.IsSupportedBuild(bytes, new[] { p });
                var st = PatchEngine.GetState(bytes, p);
                wideState.Text = supported ? (st.IsApplied() ? "(installed)" : "(not installed)") : "(unknown " + p.file + ", can't patch)";
                wideBox.Enabled = supported;
                resState.Text = "(now " + Resolution.Format(Resolution.Current()) + ")";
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
