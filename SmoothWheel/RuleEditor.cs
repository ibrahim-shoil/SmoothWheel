// SmoothWheel — smooth, trackpad-style scrolling for Windows mouse wheels.
// Copyright (C) 2026 ibrahim-shoil

using System.ComponentModel;

namespace SmoothWheel;

/// <summary>
/// Windows Forms dialogs for managing per-app profiles entirely in the GUI (issue #1),
/// so users never have to hand-edit config.json. Dark-themed via <see cref="DarkTheme"/>.
/// Adapts the card-based layout to the existing <see cref="AppProfile"/> schema:
/// <list type="bullet">
///   <item><see cref="ManageProfiles"/> — list dialog (add / edit / delete / toggle enable).</item>
///   <item><see cref="EditProfile"/> — detail form for one profile (process name, match mode,
///   disable-vs-custom, and optional setting overrides) using stacked card panels.</item>
///   <item><see cref="PickRunningApp"/> — running-app picker (search + select).</item>
/// </list>
/// All changes apply to a cloned working copy; the caller commits to the live config +
/// engine only if the user clicks OK (Cancel genuinely discards — fixes the prior
/// auto-save-on-every-mutation behavior).
/// </summary>
internal static class RuleEditor
{
    // ---- Shared layout constants ------------------------------------------
    private const int Pad = 16;
    private const int RowH = 30;
    private const int FieldGap = 8;
    private const int BtnW = 96, BtnH = 32;

    /// <summary>
    /// Show the profile-list modal. Returns true if the user accepted changes (written
    /// back into <paramref name="profiles"/> in place). Works on a deep-cloned list so
    /// Cancel truly discards — the caller decides when to persist.
    /// </summary>
    public static bool ManageProfiles(BindingList<AppProfile> profiles)
    {
        using var form = new Form
        {
            Text = "Per-App Profiles",
            StartPosition = FormStartPosition.CenterScreen,
            Size = new Size(620, 460),
            MinimumSize = new Size(560, 380),
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = DarkTheme.Bg,
        };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = DarkTheme.Bg,
            Padding = new Padding(Pad, 14, Pad, 6),
        };
        var title = new Label
        {
            Dock = DockStyle.Top,
            Text = "Per-app profiles",
            Font = new Font("Segoe UI Semibold", 13F),
            ForeColor = DarkTheme.Text,
            BackColor = DarkTheme.Bg,
            Height = 28,
        };
        var subtitle = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Each profile changes how SmoothWheel behaves in one app. Toggle Enabled to turn a profile off without deleting it.",
            ForeColor = DarkTheme.Muted,
            BackColor = DarkTheme.Bg,
            AutoSize = false,
        };
        header.Controls.Add(subtitle);
        header.Controls.Add(title);

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AutoGenerateColumns = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BorderStyle = BorderStyle.None,
            DataSource = profiles,
        };
        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Pad, 0, Pad, 0) };
        gridHost.Controls.Add(grid);

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(AppProfile.ProcessName),
            HeaderText = "App / process name",
            Name = "colProc",
            ReadOnly = true,
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(AppProfile.Match),
            HeaderText = "Match",
            Name = "colMatch",
            Width = 90,
            FillWeight = 40,
            ReadOnly = true,
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Behavior",
            Name = "colBehavior",
            Width = 110,
            FillWeight = 50,
            ReadOnly = true,
        });
        grid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            DataPropertyName = nameof(AppProfile.Enabled),
            HeaderText = "Enabled",
            Name = "colEnabled",
            Width = 64,
            FillWeight = 30,
        });
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != grid.Columns["colBehavior"]!.Index) return;
            if (grid.Rows[e.RowIndex].DataBoundItem is not AppProfile p) return;
            e.Value = p.DisableSmoothing ? "Disable" : (HasOverrides(p) ? "Custom" : "—");
        };
        // Force immediate commit of the Enabled checkbox so click-then-OK isn't lost.
        grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell)
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = DarkTheme.Bg };
        var btnAdd = MkBtn("Add…", primary: false);
        var btnEdit = MkBtn("Edit…", primary: false);
        var btnDelete = MkBtn("Delete", primary: false);
        var btnOk = MkBtn("OK", primary: true);
        var btnCancel = MkBtn("Cancel", primary: false);
        FlowLeft(footer, Pad, 12, FieldGap, btnAdd, btnEdit, btnDelete);
        FlowRight(footer, Pad, 12, FieldGap, btnCancel, btnOk);
        btnOk.DialogResult = DialogResult.OK;
        btnCancel.DialogResult = DialogResult.Cancel;

        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditCurrent(); };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete && grid.SelectedRows.Count > 0)
            {
                DeleteCurrent();
                e.Handled = true;
            }
        };
        btnAdd.Click += (_, _) => AddNew();
        btnEdit.Click += (_, _) => { if (grid.SelectedRows.Count > 0) EditCurrent(); };
        btnDelete.Click += (_, _) => { if (grid.SelectedRows.Count > 0) DeleteCurrent(); };

        void AddNew()
        {
            var p = new AppProfile { ProcessName = "", Enabled = true, DisableSmoothing = true };
            if (EditProfile(form, p))
            {
                profiles.Add(p);
                grid.ClearSelection();
                grid.Rows[profiles.Count - 1].Selected = true;
            }
        }

        void EditCurrent()
        {
            if (grid.SelectedRows[0].DataBoundItem is not AppProfile p) return;
            EditProfile(form, p);
            grid.Invalidate();
        }

        void DeleteCurrent()
        {
            if (grid.SelectedRows[0].DataBoundItem is not AppProfile p) return;
            var res = MessageBox.Show(form,
                $"Delete the profile for \"{p.ProcessName}\"?",
                "Delete profile",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (res == DialogResult.Yes) profiles.Remove(p);
        }

        form.Controls.Add(gridHost);
        form.Controls.Add(header);
        form.Controls.Add(footer);
        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;

        DarkTheme.Apply(form);
        return form.ShowDialog() == DialogResult.OK;
    }

    /// <summary>True if the profile overrides at least one tunable field.</summary>
    private static bool HasOverrides(AppProfile p) =>
        p.OverrideDuration || p.OverrideSpeed || p.OverrideMaxVel ||
        p.OverridePrecision || p.OverrideInvert;

    /// <summary>
    /// Modal editor for one profile, laid out as stacked card panels. The process name
    /// is required; "override" checkboxes express the AppProfile.Override* flags cleanly.
    /// </summary>
    private static bool EditProfile(IWin32Window owner, AppProfile profile)
    {
        using var form = new Form
        {
            Text = string.IsNullOrEmpty(profile.ProcessName) ? "New profile" : $"Edit profile — {profile.ProcessName}",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(520, 720),
            FormBorderStyle = FormBorderStyle.FixedSingle,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = DarkTheme.Bg,
        };
        using var toolTip = new ToolTip();

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = DarkTheme.Bg,
            Padding = new Padding(Pad),
        };

        int cardX = Pad, cardW = content.Width - Pad * 2 - SystemInformation.VerticalScrollBarWidth;
        int y = Pad;

        // ---- Card 1: Target app -------------------------------------------
        var cardApp = new CardPanel { Title = "Target app", Location = new Point(cardX, y), Width = cardW };
        int cy = 0;
        var lblProc = MkCaption("Process name");
        lblProc.Location = new Point(16, 8);
        cardApp.Controls.Add(lblProc);
        cy = lblProc.Bottom + 4;

        var txtProc = new TextBox { Text = profile.ProcessName, BorderStyle = BorderStyle.FixedSingle };
        var btnPick = MkBtn("Pick…", primary: false);
        void LayoutProcRow()
        {
            int innerW = cardApp.Width - 32;
            btnPick.Size = new Size(80, 28);
            btnPick.Location = new Point(16 + innerW - btnPick.Width, cy);
            txtProc.Size = new Size(innerW - btnPick.Width - 8, 28);
            txtProc.Location = new Point(16, cy);
        }
        cardApp.Resize += (_, _) => LayoutProcRow();
        LayoutProcRow();
        cardApp.Controls.Add(txtProc);
        cardApp.Controls.Add(btnPick);
        cy += 28 + FieldGap;

        btnPick.Click += (_, _) =>
        {
            if (PickRunningApp(form) is { } entry)
            {
                txtProc.Text = entry.ProcessName;
                txtProc.Tag = entry.ExePath;
                toolTip.SetToolTip(txtProc, entry.ExePath);
            }
        };

        var lblMatch = MkCaption("Match mode");
        lblMatch.Location = new Point(16, cy);
        cardApp.Controls.Add(lblMatch);
        cy = lblMatch.Bottom + 4;
        var cmbMatch = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DataSource = Enum.GetValues(typeof(MatchMode)),
            Location = new Point(16, cy),
            Size = new Size(200, 28),
        };
        cmbMatch.SelectedItem = profile.Match;
        cardApp.Controls.Add(cmbMatch);
        cy += 28 + FieldGap;

        cardApp.Height = cy + 8;
        content.Controls.Add(cardApp);
        y = cardApp.Bottom + FieldGap;

        // ---- Card 2: Behavior ---------------------------------------------
        var cardBehavior = new CardPanel { Title = "Behavior", Location = new Point(cardX, y), Width = cardW };
        var chkDisable = new DarkCheckBox
        {
            Text = "Disable SmoothWheel for this app (passthrough)",
            Checked = profile.DisableSmoothing,
            Location = new Point(16, 16),
        };
        cardBehavior.Controls.Add(chkDisable);
        cardBehavior.Height = chkDisable.Bottom + 16;
        content.Controls.Add(cardBehavior);
        y = cardBehavior.Bottom + FieldGap;

        // ---- Card 3: Setting overrides ------------------------------------
        var cardOverrides = new CardPanel { Title = "Setting overrides", Location = new Point(cardX, y), Width = cardW };
        var overridesHint = new Label
        {
            Text = "Tick a row to override that setting for this app. Leave unticked to use the global value.",
            ForeColor = DarkTheme.Muted,
            BackColor = DarkTheme.Card,
            AutoSize = false,
            Location = new Point(16, 12),
            Size = new Size(cardOverrides.Width - 32, 32),
        };
        cardOverrides.Controls.Add(overridesHint);
        cardOverrides.Resize += (_, _) => overridesHint.Width = cardOverrides.Width - 32;
        cy = overridesHint.Bottom + 12;

        // overrideChecks collects the per-row override checkboxes so the
        // "Disable" toggle can enable/disable them all together.
        var overrideChecks = new List<CheckBox>();
        var overrideInputs = new List<Control>();
        void AddRow(string caption, Control input, CheckBox overrideCheck, Action commit)
        {
            overrideCheck.Text = caption;
            overrideCheck.Location = new Point(16, cy + 4);
            input.Location = new Point(220, cy);
            input.Size = new Size(cardOverrides.Width - 220 - 16, 28);
            input.Enabled = false;
            cardOverrides.Controls.Add(overrideCheck);
            cardOverrides.Controls.Add(input);
            cy += RowH;
            overrideChecks.Add(overrideCheck);
            overrideInputs.Add(input);
            overrideCheck.CheckedChanged += (_, _) =>
            {
                input.Enabled = overrideCheck.Checked;
                commit();
            };
        }

        var numDuration = new NumericUpDown { Minimum = 40, Maximum = 1000, Increment = 10, DecimalPlaces = 0 };
        numDuration.Value = Math.Clamp(profile.DurationMs, 40, 1000);
        CheckBox chkDurationOverride = new();
        AddRow("Glide duration (ms)", numDuration, chkDurationOverride,
            () => { profile.OverrideDuration = chkDurationOverride.Checked; profile.DurationMs = (int)numDuration.Value; });
        chkDurationOverride.Checked = profile.OverrideDuration;

        var numSpeed = new NumericUpDown { Minimum = 0.25m, Maximum = 5.0m, Increment = 0.1m, DecimalPlaces = 2 };
        numSpeed.Value = (decimal)Math.Clamp(profile.SpeedFactor, 0.25, 5.0);
        CheckBox chkSpeedOverride = new();
        AddRow("Speed (x)", numSpeed, chkSpeedOverride,
            () => { profile.OverrideSpeed = chkSpeedOverride.Checked; profile.SpeedFactor = (double)numSpeed.Value; });
        chkSpeedOverride.Checked = profile.OverrideSpeed;

        var numMaxVel = new NumericUpDown { Minimum = 1m, Maximum = 12m, Increment = 0.5m, DecimalPlaces = 1 };
        numMaxVel.Value = (decimal)Math.Clamp(profile.MaxVelocity, 1, 12);
        CheckBox chkMaxVelOverride = new();
        AddRow("Max momentum (x)", numMaxVel, chkMaxVelOverride,
            () => { profile.OverrideMaxVel = chkMaxVelOverride.Checked; profile.MaxVelocity = (double)numMaxVel.Value; });
        chkMaxVelOverride.Checked = profile.OverrideMaxVel;

        var numPrecision = new NumericUpDown { Minimum = 2, Maximum = 64, Increment = 2, DecimalPlaces = 0 };
        numPrecision.Value = Math.Clamp(profile.Precision, 2, 64);
        CheckBox chkPrecisionOverride = new();
        AddRow("Precision (steps/notch)", numPrecision, chkPrecisionOverride,
            () => { profile.OverridePrecision = chkPrecisionOverride.Checked; profile.Precision = (int)numPrecision.Value; });
        chkPrecisionOverride.Checked = profile.OverridePrecision;

        var chkInvert = new DarkCheckBox { Text = "Inverted" };
        chkInvert.Checked = profile.InvertDirection;
        CheckBox chkInvertOverride = new();
        AddRow("Invert direction", chkInvert, chkInvertOverride,
            () => { profile.OverrideInvert = chkInvertOverride.Checked; profile.InvertDirection = chkInvert.Checked; });
        chkInvertOverride.Checked = profile.OverrideInvert;

        cardOverrides.Resize += (_, _) =>
        {
            foreach (var inp in overrideInputs)
                inp.Width = cardOverrides.Width - 220 - 16;
        };

        cardOverrides.Height = cy + 12;
        content.Controls.Add(cardOverrides);

        // Disable disables the overrides card (visually + logically).
        chkDisable.CheckedChanged += (_, _) =>
        {
            bool on = !chkDisable.Checked;
            foreach (var c in overrideChecks) c.Enabled = on;
            cardOverrides.Enabled = on;
            cardOverrides.BackColor = on ? DarkTheme.Card : DarkTheme.Bg;
        };
        bool disableOff = !chkDisable.Checked;
        foreach (var c in overrideChecks) c.Enabled = disableOff;
        cardOverrides.Enabled = disableOff;
        cardOverrides.BackColor = disableOff ? DarkTheme.Card : DarkTheme.Bg;

        // ---- Footer: Cancel / OK ------------------------------------------
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = DarkTheme.Bg };
        var btnOk = MkBtn("OK", primary: true);
        var btnCancel = MkBtn("Cancel", primary: false);
        btnOk.DialogResult = DialogResult.OK;
        btnCancel.DialogResult = DialogResult.Cancel;
        FlowRight(footer, Pad, 12, FieldGap, btnCancel, btnOk);

        form.Controls.Add(content);
        form.Controls.Add(footer);
        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;

        // Commit on OK only; validation in FormClosing. NormalizeProcessName accepts
        // pasted full paths / ".exe" so "C:\...\AfterFX.exe" becomes "AfterFX".
        // Note: the per-field Override*/value flags were already written live as the
        // user toggled each override checkbox (see AddRow's commit callback), so here
        // we only finalize the top-level fields.
        void CommitToProfile()
        {
            profile.ProcessName = NormalizeProcessName(txtProc.Text);
            profile.Match = (MatchMode)cmbMatch.SelectedItem!;
            profile.DisableSmoothing = chkDisable.Checked;
            profile.Enabled = true;
            profile.Clamp();
        }

        form.FormClosing += (_, e) =>
        {
            if (form.DialogResult != DialogResult.OK) return;
            string name = NormalizeProcessName(txtProc.Text);
            if (name.Length == 0)
            {
                MessageBox.Show(owner, "Please enter a process name (the exe name without .exe), or use Pick… to choose a running app.",
                    "Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtProc.Focus();
                e.Cancel = true;
                return;
            }
            CommitToProfile();
        };

        DarkTheme.Apply(form);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    /// <summary>
    /// Reduce whatever the user typed/pasted into the bare process name we match
    /// against: a full path or "foo.exe" becomes "foo". Empty stays empty.
    /// </summary>
    private static string NormalizeProcessName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string name = Path.GetFileNameWithoutExtension(raw.Trim());
        return name ?? "";
    }

    /// <summary>
    /// Modal picker listing the apps currently open (via the Win32 process API — see
    /// <see cref="RunningApps"/>). Returns the chosen entry, or null if cancelled.
    /// </summary>
    private static RunningApps.AppEntry? PickRunningApp(IWin32Window owner)
    {
        var apps = RunningApps.Snapshot();
        if (apps.Count == 0)
        {
            MessageBox.Show(owner,
                "No visible application windows found.\nOpen the app you want to " +
                "control, then try Pick… again.",
                "Pick running app", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        using var form = new Form
        {
            Text = "Pick a running app",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(620, 500),
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = DarkTheme.Bg,
        };

        var searchHost = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = DarkTheme.Bg, Padding = new Padding(Pad, 10, Pad, 6) };
        var search = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Search by title or process name…",
            BorderStyle = BorderStyle.FixedSingle,
        };
        searchHost.Controls.Add(search);

        var list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            BorderStyle = BorderStyle.None,
        };
        list.Columns.Add("Window title", 280);
        list.Columns.Add("Process", 130);
        list.Columns.Add("Path", 360);
        var listHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Pad, 4, Pad, 4) };
        listHost.Controls.Add(list);

        var pathLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 24,
            Padding = new Padding(Pad, 0, Pad, 0),
            Text = "",
            ForeColor = DarkTheme.Muted,
            BackColor = DarkTheme.Bg,
            AutoEllipsis = true,
        };

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = DarkTheme.Bg };
        var btnOk = MkBtn("Select", primary: true);
        var btnCancel = MkBtn("Cancel", primary: false);
        btnOk.DialogResult = DialogResult.OK;
        btnCancel.DialogResult = DialogResult.Cancel;
        FlowRight(footer, Pad, 12, FieldGap, btnCancel, btnOk);

        void Populate(string filter)
        {
            list.Items.Clear();
            foreach (var a in apps)
            {
                if (filter.Length > 0 &&
                    !a.Title.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                    !a.ProcessName.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                    !a.ExePath.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
                var item = new ListViewItem(a.Title) { Tag = a };
                item.SubItems.Add(a.ProcessName);
                item.SubItems.Add(a.ExePath);
                list.Items.Add(item);
            }
        }
        Populate("");

        search.TextChanged += (_, _) => Populate(search.Text.Trim());
        list.SelectedIndexChanged += (_, _) =>
        {
            if (list.SelectedItems.Count == 0) { pathLabel.Text = ""; return; }
            if (list.SelectedItems[0].Tag is RunningApps.AppEntry a)
                pathLabel.Text = a.ExePath.Length > 0 ? a.ExePath : "(path unavailable)";
        };
        list.DoubleClick += (_, _) =>
        {
            if (list.SelectedItems.Count > 0) form.DialogResult = DialogResult.OK;
        };

        form.Controls.Add(listHost);
        form.Controls.Add(searchHost);
        form.Controls.Add(pathLabel);
        form.Controls.Add(footer);
        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;

        RunningApps.AppEntry? chosen = null;
        form.FormClosing += (_, e) =>
        {
            if (e.CloseReason == CloseReason.None && form.DialogResult != DialogResult.OK) return;
            if (form.DialogResult == DialogResult.OK && list.SelectedItems.Count > 0)
                chosen = list.SelectedItems[0].Tag as RunningApps.AppEntry;
        };

        DarkTheme.Apply(form);
        return form.ShowDialog(owner) == DialogResult.OK ? chosen : null;
    }

    // ---- Small layout helpers (shared across all dialogs) -----------------

    private static Button MkBtn(string text, bool primary)
    {
        var b = new Button { Text = text, Size = new Size(BtnW, BtnH) };
        if (primary) b.Tag = DarkTheme.PrimaryTag;
        return b;
    }

    private static Label MkCaption(string text) => new()
    {
        Text = text,
        ForeColor = DarkTheme.Muted,
        BackColor = DarkTheme.Card,
        AutoSize = true,
        Font = new Font("Segoe UI", 8.5F),
    };

    private static void FlowLeft(Panel host, int padX, int padY, int gap, params Button[] buttons)
    {
        int x = padX;
        foreach (var b in buttons)
        {
            b.Location = new Point(x, padY);
            host.Controls.Add(b);
            x += b.Width + gap;
        }
    }

    private static void FlowRight(Panel host, int padX, int padY, int gap, params Button[] buttons)
    {
        void Layout()
        {
            int x = host.Width - padX;
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                var b = buttons[i];
                x -= b.Width;
                b.Location = new Point(x, padY);
                x -= gap;
            }
        }
        Layout();
        host.Resize += (_, _) => Layout();
        foreach (var b in buttons) host.Controls.Add(b);
    }
}
