// SmoothWheel — smooth, trackpad-style scrolling for Windows mouse wheels.
// Copyright (C) 2026 ibrahim-shoil

using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace SmoothWheel;

public sealed class EditProfileForm : Form
{
    private readonly AppProfile _profile;

    private TextBox _txtProcessName = null!;
    private Button _btnPick = null!;
    private ComboBox _cmbMatchMode = null!;
    private RadioButton _rdoDisable = null!;
    private RadioButton _rdoCustom = null!;

    private Panel _cardOverrides = null!;
    private CheckBox _chkDuration = null!;
    private Label _lblDuration = null!;
    private NumericUpDown _numDuration = null!;

    private CheckBox _chkSpeed = null!;
    private Label _lblSpeed = null!;
    private NumericUpDown _numSpeed = null!;

    private CheckBox _chkMaxVel = null!;
    private Label _lblMaxVel = null!;
    private NumericUpDown _numMaxVel = null!;

    private CheckBox _chkPrecision = null!;
    private Label _lblPrecision = null!;
    private NumericUpDown _numPrecision = null!;

    private CheckBox _chkInvert = null!;
    private Label _lblInvert = null!;
    private ComboBox _cmbInvert = null!;

    private Button _btnCancel = null!;
    private Button _btnOK = null!;

    public EditProfileForm(AppProfile profile)
    {
        _profile = profile.Clone();
        DebugLog.AlwaysLog($"EditProfileForm created for process: '{_profile.ProcessName}'.");
        InitializeComponent();
        LoadProfileData();

        FormClosing += OnFormClosing;
        Shown += (_, _) =>
        {
            _txtProcessName.Focus();
            _txtProcessName.SelectAll();
        };
    }

    public AppProfile Profile => _profile;

    private void InitializeComponent()
    {
        Text = string.IsNullOrWhiteSpace(_profile.ProcessName)
            ? "Add App Profile"
            : $"Edit profile — {_profile.ProcessName}";

        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 30, 34);
        ForeColor = Color.FromArgb(240, 240, 240);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        Icon = TrayApp.BuildIcon();

        int y = 18;

        // ── Header ──
        var lblTitle = new Label
        {
            Text = "App Target Tuning",
            Font = new Font("Segoe UI", 15f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(20, y),
            AutoSize = true
        };
        Controls.Add(lblTitle);
        y += 32;

        var lblSub = new Label
        {
            Text = "Configure per-application scrolling overrides or disable smoothing.",
            ForeColor = Color.FromArgb(180, 180, 190),
            Location = new Point(20, y),
            AutoSize = true
        };
        Controls.Add(lblSub);
        y += 34;

        // ── Card 1: Process Target ──
        var cardTarget = new Panel
        {
            Location = new Point(20, y),
            Size = new Size(430, 120),
            BackColor = Color.FromArgb(38, 38, 42)
        };

        cardTarget.Controls.Add(new Label
        {
            Text = "Process Name:",
            Location = new Point(14, 16),
            AutoSize = true,
            ForeColor = Color.White
        });

        _txtProcessName = new TextBox
        {
            Location = new Point(135, 13),
            Size = new Size(205, 26),
            BackColor = Color.FromArgb(50, 50, 56),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        cardTarget.Controls.Add(_txtProcessName);

        _btnPick = new Button
        {
            Text = "Pick...",
            Location = new Point(346, 12),
            Size = new Size(70, 28),
            BackColor = Color.FromArgb(55, 55, 62),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnPick.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 90);
        _btnPick.Click += OnPickProcess;
        cardTarget.Controls.Add(_btnPick);

        cardTarget.Controls.Add(new Label
        {
            Text = "Match Mode:",
            Location = new Point(14, 52),
            AutoSize = true,
            ForeColor = Color.White
        });

        _cmbMatchMode = new ComboBox
        {
            Location = new Point(135, 49),
            Size = new Size(281, 26),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(50, 50, 56),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _cmbMatchMode.Items.AddRange(new object[] { "Equals (Exact executable name)", "Contains (Substring match)" });
        cardTarget.Controls.Add(_cmbMatchMode);

        cardTarget.Controls.Add(new Label
        {
            Text = "e.g., AfterFX, photoshop, chrome (without .exe)",
            Location = new Point(135, 82),
            AutoSize = true,
            Font = new Font("Segoe UI", 8.25f, FontStyle.Italic),
            ForeColor = Color.FromArgb(160, 160, 170)
        });

        Controls.Add(cardTarget);
        y += 132;

        // ── Card 2: Behavior ──
        var cardBehavior = new Panel
        {
            Location = new Point(20, y),
            Size = new Size(430, 95),
            BackColor = Color.FromArgb(38, 38, 42)
        };

        cardBehavior.Controls.Add(new Label
        {
            Text = "BEHAVIOR",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(228, 74, 39),
            Location = new Point(14, 10),
            AutoSize = true
        });

        _rdoDisable = new RadioButton
        {
            Text = "Disable SmoothWheel for this app",
            Location = new Point(14, 34),
            AutoSize = true,
            ForeColor = Color.White
        };
        _rdoDisable.CheckedChanged += (_, _) => UpdateOverrideState();
        cardBehavior.Controls.Add(_rdoDisable);

        _rdoCustom = new RadioButton
        {
            Text = "Apply custom settings for this app",
            Location = new Point(14, 62),
            AutoSize = true,
            ForeColor = Color.White
        };
        _rdoCustom.CheckedChanged += (_, _) => UpdateOverrideState();
        cardBehavior.Controls.Add(_rdoCustom);

        Controls.Add(cardBehavior);
        y += 110;

        // ── Card 3: Setting Overrides ──
        _cardOverrides = new Panel
        {
            Location = new Point(20, y),
            Size = new Size(430, 228),
            BackColor = Color.FromArgb(38, 38, 42)
        };

        _cardOverrides.Controls.Add(new Label
        {
            Text = "SETTING OVERRIDES",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(228, 74, 39),
            Location = new Point(14, 10),
            AutoSize = true
        });

        int oy = 36;

        // Duration
        CreateOverrideRow("Glide duration:", oy, _cardOverrides,
            out _chkDuration, out _lblDuration, out _numDuration,
            40, 1000, 0, 100, "ms");

        // Speed
        oy += 36;
        CreateOverrideRow("Speed multiplier:", oy, _cardOverrides,
            out _chkSpeed, out _lblSpeed, out _numSpeed,
            0.5m, 5.0m, 1, 1.5m, "x");
        _numSpeed.Increment = 0.1m;

        // Max Velocity
        oy += 36;
        CreateOverrideRow("Max momentum:", oy, _cardOverrides,
            out _chkMaxVel, out _lblMaxVel, out _numMaxVel,
            1.0m, 10.0m, 1, 3.0m, "x");
        _numMaxVel.Increment = 0.5m;

        // Precision
        oy += 36;
        CreateOverrideRow("Precision:", oy, _cardOverrides,
            out _chkPrecision, out _lblPrecision, out _numPrecision,
            2, 64, 0, 12, "steps / notch");

        // Invert
        oy += 36;
        _chkInvert = new CheckBox { Location = new Point(14, oy + 2), Size = new Size(20, 20) };
        _lblInvert = new Label { Text = "Invert direction:", Location = new Point(36, oy + 2), AutoSize = true, ForeColor = Color.White };
        _cmbInvert = new ComboBox
        {
            Location = new Point(168, oy),
            Size = new Size(130, 26),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(50, 50, 56),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _cmbInvert.Items.AddRange(new object[] { "Inverted", "Normal" });

        _chkInvert.CheckedChanged += (_, _) => UpdateOverrideState();
        _lblInvert.Click += (_, _) => { if (_rdoCustom.Checked) _chkInvert.Checked = !_chkInvert.Checked; };

        _cardOverrides.Controls.Add(_chkInvert);
        _cardOverrides.Controls.Add(_lblInvert);
        _cardOverrides.Controls.Add(_cmbInvert);

        Controls.Add(_cardOverrides);

        // ── Bottom Action Buttons ──
        _btnCancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(200, y),
            Size = new Size(115, 38),
            BackColor = Color.FromArgb(50, 50, 56),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnCancel.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 82);
        Controls.Add(_btnCancel);

        _btnOK = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(330, y),
            Size = new Size(120, 38),
            BackColor = Color.FromArgb(228, 74, 39),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnOK.FlatAppearance.BorderSize = 0;
        Controls.Add(_btnOK);

        AcceptButton = _btnOK;
        CancelButton = _btnCancel;
    }

    private void CreateOverrideRow(string labelText, int yPos, Control parent,
        out CheckBox chk, out Label lbl, out NumericUpDown nud,
        decimal min, decimal max, int decimals, decimal defaultVal, string unitText)
    {
        chk = new CheckBox
        {
            Location = new Point(14, yPos + 2),
            Size = new Size(20, 20)
        };

        lbl = new Label
        {
            Text = labelText,
            Location = new Point(36, yPos + 2),
            AutoSize = true,
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };

        nud = new NumericUpDown
        {
            Location = new Point(168, yPos),
            Size = new Size(90, 26),
            Minimum = min,
            Maximum = max,
            DecimalPlaces = decimals,
            Value = defaultVal,
            BackColor = Color.FromArgb(50, 50, 56),
            ForeColor = Color.White
        };

        var currentChk = chk;
        chk.CheckedChanged += (_, _) => UpdateOverrideState();
        lbl.Click += (_, _) => { if (_rdoCustom.Checked) currentChk.Checked = !currentChk.Checked; };

        parent.Controls.Add(chk);
        parent.Controls.Add(lbl);
        parent.Controls.Add(nud);
        parent.Controls.Add(new Label
        {
            Text = unitText,
            Location = new Point(268, yPos + 3),
            AutoSize = true,
            ForeColor = Color.FromArgb(180, 180, 190)
        });
    }

    private void OnPickProcess(object? sender, EventArgs e)
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer()
        };

        try
        {
            var processes = Process.GetProcesses()
                .Where(p => !string.IsNullOrWhiteSpace(p.MainWindowTitle))
                .OrderBy(p => p.ProcessName)
                .GroupBy(p => p.ProcessName)
                .Select(g => g.First())
                .ToList();

            if (processes.Count > 0)
            {
                var lblHeader = new ToolStripMenuItem("Running Applications:") { Enabled = false };
                menu.Items.Add(lblHeader);

                foreach (var proc in processes)
                {
                    string procName = proc.ProcessName;
                    string title = proc.MainWindowTitle;
                    if (title.Length > 35) title = title[..35] + "...";

                    var item = new ToolStripMenuItem($"{procName}  —  \"{title}\"", null, (_, _) =>
                    {
                        _txtProcessName.Text = procName;
                    });
                    menu.Items.Add(item);
                }

                menu.Items.Add(new ToolStripSeparator());
            }
        }
        catch { }

        menu.Items.Add(new ToolStripMenuItem("Browse for .exe file...", null, (_, _) =>
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
                Title = "Select Target Application"
            };
            if (ofd.ShowDialog(this) == DialogResult.OK)
            {
                _txtProcessName.Text = Path.GetFileNameWithoutExtension(ofd.FileName);
            }
        }));

        menu.Show(_btnPick, new Point(0, _btnPick.Height + 2));
    }

    private void LoadProfileData()
    {
        _txtProcessName.Text = _profile.ProcessName;
        _cmbMatchMode.SelectedIndex = _profile.Match == MatchMode.Contains ? 1 : 0;

        if (_profile.DisableSmoothing)
            _rdoDisable.Checked = true;
        else
            _rdoCustom.Checked = true;

        _chkDuration.Checked = _profile.OverrideDuration;
        _numDuration.Value = Math.Clamp(_profile.DurationMs, 40, 1000);

        _chkSpeed.Checked = _profile.OverrideSpeed;
        _numSpeed.Value = (decimal)Math.Clamp(_profile.SpeedFactor, 0.5, 5.0);

        _chkMaxVel.Checked = _profile.OverrideMaxVel;
        _numMaxVel.Value = (decimal)Math.Clamp(_profile.MaxVelocity, 1.0, 10.0);

        _chkPrecision.Checked = _profile.OverridePrecision;
        _numPrecision.Value = Math.Clamp(_profile.Precision, 2, 64);

        _chkInvert.Checked = _profile.OverrideInvert;
        _cmbInvert.SelectedIndex = _profile.InvertDirection ? 0 : 1;

        UpdateOverrideState();
    }

    private void UpdateOverrideState()
    {
        bool isCustom = _rdoCustom.Checked;
        _cardOverrides.Visible = isCustom;

        int buttonY = isCustom ? 570 : 330;
        int clientH = isCustom ? 626 : 385;

        _btnCancel.Location = new Point(200, buttonY);
        _btnOK.Location = new Point(330, buttonY);
        ClientSize = new Size(470, clientH);

        if (isCustom)
        {
            _chkDuration.Enabled = true;
            _chkSpeed.Enabled = true;
            _chkMaxVel.Enabled = true;
            _chkPrecision.Enabled = true;
            _chkInvert.Enabled = true;

            Color activeLabelFg = Color.White;
            Color inactiveLabelFg = Color.FromArgb(160, 160, 170);

            _lblDuration.ForeColor = _chkDuration.Checked ? activeLabelFg : inactiveLabelFg;
            _lblSpeed.ForeColor = _chkSpeed.Checked ? activeLabelFg : inactiveLabelFg;
            _lblMaxVel.ForeColor = _chkMaxVel.Checked ? activeLabelFg : inactiveLabelFg;
            _lblPrecision.ForeColor = _chkPrecision.Checked ? activeLabelFg : inactiveLabelFg;
            _lblInvert.ForeColor = _chkInvert.Checked ? activeLabelFg : inactiveLabelFg;

            SetInputState(_numDuration, _chkDuration.Checked);
            SetInputState(_numSpeed, _chkSpeed.Checked);
            SetInputState(_numMaxVel, _chkMaxVel.Checked);
            SetInputState(_numPrecision, _chkPrecision.Checked);
            SetInputState(_cmbInvert, _chkInvert.Checked);
        }
    }

    private static void SetInputState(Control ctrl, bool active)
    {
        ctrl.Enabled = active;
        if (active)
        {
            ctrl.BackColor = Color.FromArgb(50, 50, 56);
            ctrl.ForeColor = Color.White;
        }
        else
        {
            ctrl.BackColor = Color.FromArgb(35, 35, 40);
            ctrl.ForeColor = Color.FromArgb(130, 130, 140);
        }
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        DebugLog.AlwaysLog($"EditProfileForm closing. DialogResult={DialogResult}, CloseReason={e.CloseReason}, Cancel={e.Cancel}.");
        if (DialogResult == DialogResult.OK)
        {
            // NormalizeProcessName accepts pasted full paths ("C:\...\AfterFX.exe"),
            // bare "AfterFX.exe", or just "AfterFX" — all become "AfterFX".
            string proc = AppProfile.NormalizeProcessName(_txtProcessName.Text);

            if (string.IsNullOrEmpty(proc))
            {
                DebugLog.AlwaysLog("EditProfileForm validation failed: process name is empty.");
                MessageBox.Show(this, "Please enter or pick a process name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }

            _profile.ProcessName = proc;
            _profile.Match = _cmbMatchMode.SelectedIndex == 1 ? MatchMode.Contains : MatchMode.Equals;
            _profile.DisableSmoothing = _rdoDisable.Checked;
            _profile.OverrideDuration = _chkDuration.Checked;
            _profile.DurationMs = (int)_numDuration.Value;
            _profile.OverrideSpeed = _chkSpeed.Checked;
            _profile.SpeedFactor = (double)_numSpeed.Value;
            _profile.OverrideMaxVel = _chkMaxVel.Checked;
            _profile.MaxVelocity = (double)_numMaxVel.Value;
            _profile.OverridePrecision = _chkPrecision.Checked;
            _profile.Precision = (int)_numPrecision.Value;
            _profile.OverrideInvert = _chkInvert.Checked;
            _profile.InvertDirection = _cmbInvert.SelectedIndex == 0;
            DebugLog.AlwaysLog($"EditProfileForm saved profile: ProcessName='{_profile.ProcessName}', DisableSmoothing={_profile.DisableSmoothing}.");
        }
    }
}
