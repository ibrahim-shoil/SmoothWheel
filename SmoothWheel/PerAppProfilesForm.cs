// SmoothWheel — smooth, trackpad-style scrolling for Windows mouse wheels.
// Copyright (C) 2026 ibrahim-shoil

using System.Drawing;
using System.Windows.Forms;

namespace SmoothWheel;

public sealed class PerAppProfilesForm : Form
{
    private readonly Config _config;
    private readonly List<AppProfile> _profiles;
    private ListView _listView = null!;

    public PerAppProfilesForm(Config config)
    {
        _config = config;
        _profiles = config.Profiles.Select(p => p.Clone()).ToList();
        DebugLog.AlwaysLog($"PerAppProfilesForm initialized with {_profiles.Count} profiles.");

        InitializeComponent();
        PopulateList();

        FormClosing += OnFormClosing;
    }

    private void InitializeComponent()
    {
        Text = "Custom Profiles";
        Size = new Size(580, 480);
        MinimumSize = new Size(520, 400);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(24, 24, 27);
        ForeColor = Color.FromArgb(240, 240, 240);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        Icon = TrayApp.BuildIcon();

        // ── Top Header Panel ──
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            Padding = new Padding(20, 12, 20, 5),
            BackColor = Color.FromArgb(24, 24, 27)
        };

        var lblTitle = new Label
        {
            Text = "Custom profiles",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(18, 8),
            AutoSize = true
        };
        pnlHeader.Controls.Add(lblTitle);

        var lblSub = new Label
        {
            Text = "Each profile changes how SmoothWheel behaves in specific applications. Double-click a row to edit.",
            Location = new Point(20, 40),
            Size = new Size(520, 26),
            ForeColor = Color.FromArgb(160, 160, 170),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular)
        };
        pnlHeader.Controls.Add(lblSub);

        Controls.Add(pnlHeader);

        // ── Main Table Grid Panel ──
        var pnlGridContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 5, 20, 10)
        };

        // ListView control
        _listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            OwnerDraw = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BackColor = Color.FromArgb(32, 32, 36),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        _listView.Columns.Add("App / process name", 170);
        _listView.Columns.Add("Match", 100);
        _listView.Columns.Add("Behavior", 140);
        _listView.Columns.Add("Status", 100);

        _listView.DrawColumnHeader += OnDrawColumnHeader;
        _listView.DrawItem += OnDrawItem;
        _listView.DrawSubItem += OnDrawSubItem;

        _listView.DoubleClick += (_, _) => OnEdit();
        _listView.MouseClick += OnListMouseClick;

        pnlGridContainer.Controls.Add(_listView);
        Controls.Add(pnlGridContainer);

        // ── Bottom Action Bar ──
        var pnlBottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            Padding = new Padding(20, 10, 20, 15),
            BackColor = Color.FromArgb(24, 24, 27)
        };

        var btnAdd = CreateButton("Add...", 20, 10, OnAdd);
        var btnEdit = CreateButton("Edit...", 110, 10, OnEdit);
        var btnDelete = CreateButton("Delete", 200, 10, OnDelete);

        pnlBottom.Controls.Add(btnAdd);
        pnlBottom.Controls.Add(btnEdit);
        pnlBottom.Controls.Add(btnDelete);

        var btnOK = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Location = new Point(440, 10),
            Size = new Size(100, 34),
            BackColor = Color.FromArgb(228, 74, 39),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnOK.FlatAppearance.BorderSize = 0;
        pnlBottom.Controls.Add(btnOK);

        var btnCancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(330, 10),
            Size = new Size(100, 34),
            BackColor = Color.FromArgb(45, 45, 50),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnCancel.FlatAppearance.BorderColor = Color.FromArgb(65, 65, 70);
        pnlBottom.Controls.Add(btnCancel);

        Controls.Add(pnlBottom);
        AcceptButton = btnOK;
        CancelButton = btnCancel;
    }

    private Button CreateButton(string text, int x, int y, EventHandler onClick)
    {
        var btn = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(82, 34),
            BackColor = Color.FromArgb(42, 42, 46),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btn.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 65);
        btn.Click += onClick;
        return btn;
    }

    private void PopulateList()
    {
        DebugLog.AlwaysLog($"PopulateList called. _profiles count: {_profiles.Count}");
        _listView.Items.Clear();
        foreach (var prof in _profiles)
        {
            var lvi = new ListViewItem(prof.ProcessName)
            {
                Tag = prof
            };
            lvi.SubItems.Add(prof.Match.ToString());
            lvi.SubItems.Add(prof.GetBehaviorSummary());
            lvi.SubItems.Add(prof.Enabled ? "Enabled" : "Disabled");
            _listView.Items.Add(lvi);
            DebugLog.AlwaysLog($"ListView added item: '{prof.ProcessName}', Match={prof.Match}, Behavior={prof.GetBehaviorSummary()}, Enabled={prof.Enabled}");
        }
        _listView.Refresh();
        DebugLog.AlwaysLog($"PopulateList complete. _listView.Items.Count = {_listView.Items.Count}");
    }

    private void SaveConfig()
    {
        _config.Profiles = _profiles;
        _config.Save();
        DebugLog.AlwaysLog($"Auto-saved {_profiles.Count} profiles to config.json.");
    }

    private void OnDrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        using var brush = new SolidBrush(Color.FromArgb(42, 42, 48));
        e.Graphics.FillRectangle(brush, e.Bounds);
        using var pen = new Pen(Color.FromArgb(65, 65, 72));
        e.Graphics.DrawLine(pen, e.Bounds.Right - 1, e.Bounds.Top, e.Bounds.Right - 1, e.Bounds.Bottom);
        e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

        TextRenderer.DrawText(e.Graphics, e.Header!.Text, Font,
            new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 4, e.Bounds.Width - 12, e.Bounds.Height - 4),
            Color.FromArgb(220, 220, 230), TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }

    private void OnDrawItem(object? sender, DrawListViewItemEventArgs e)
    {
        e.DrawDefault = false;
    }

    private void OnDrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        bool isSelected = e.Item!.Selected;
        Color bg = isSelected ? Color.FromArgb(65, 50, 45) : Color.FromArgb(32, 32, 36);
        using (var bgBrush = new SolidBrush(bg))
        {
            e.Graphics.FillRectangle(bgBrush, e.Bounds);
        }

        if (e.ColumnIndex == 3) // Status column
        {
            var prof = (AppProfile)e.Item.Tag!;
            string statusText = prof.Enabled ? "[x] Enabled" : "[  ] Disabled";
            Color fg = prof.Enabled ? Color.FromArgb(228, 90, 50) : Color.FromArgb(150, 150, 160);
            TextRenderer.DrawText(e.Graphics, statusText, Font,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
        else
        {
            Color fg = isSelected ? Color.White : Color.FromArgb(240, 240, 240);
            TextRenderer.DrawText(e.Graphics, e.SubItem!.Text, Font,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    private void OnListMouseClick(object? sender, MouseEventArgs e)
    {
        var hit = _listView.HitTest(e.Location);
        if (hit.Item != null && hit.SubItem != null)
        {
            int colIndex = hit.Item.SubItems.IndexOf(hit.SubItem);
            if (colIndex == 3 && hit.Item.Tag is AppProfile prof)
            {
                prof.Enabled = !prof.Enabled;
                DebugLog.AlwaysLog($"Toggled profile enabled state for '{prof.ProcessName}' to {prof.Enabled}");
                PopulateList();
                SaveConfig();
            }
        }
    }

    private void OnAdd(object? sender, EventArgs e)
    {
        DebugLog.AlwaysLog("User clicked 'Add...' button.");
        var newProf = new AppProfile { ProcessName = "" };
        using var dlg = new EditProfileForm(newProf);
        var res = dlg.ShowDialog(this);
        DebugLog.AlwaysLog($"EditProfileForm dialog returned: {res}");

        if (res == DialogResult.OK)
        {
            var p = dlg.Profile;
            DebugLog.AlwaysLog($"Adding new profile to list. ProcessName: '{p.ProcessName}', Count before: {_profiles.Count}");
            _profiles.Add(p);
            DebugLog.AlwaysLog($"Count after: {_profiles.Count}");

            PopulateList();
            SaveConfig();
        }
    }

    private void OnEdit()
    {
        if (_listView.SelectedItems.Count == 0) return;
        var selectedProf = (AppProfile)_listView.SelectedItems[0].Tag!;
        DebugLog.AlwaysLog($"Editing profile '{selectedProf.ProcessName}'");
        using var dlg = new EditProfileForm(selectedProf);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            int idx = _profiles.IndexOf(selectedProf);
            if (idx >= 0)
            {
                _profiles[idx] = dlg.Profile;
                DebugLog.AlwaysLog($"Updated profile at index {idx}");
                PopulateList();
                SaveConfig();
            }
        }
    }

    private void OnEdit(object? sender, EventArgs e) => OnEdit();

    private void OnDelete(object? sender, EventArgs e)
    {
        if (_listView.SelectedItems.Count == 0) return;
        var selectedProf = (AppProfile)_listView.SelectedItems[0].Tag!;
        DebugLog.AlwaysLog($"User requested delete profile '{selectedProf.ProcessName}'");
        var res = MessageBox.Show(this, $"Are you sure you want to delete profile for '{selectedProf.ProcessName}'?",
            "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (res == DialogResult.Yes)
        {
            _profiles.Remove(selectedProf);
            DebugLog.AlwaysLog($"Profile '{selectedProf.ProcessName}' deleted.");
            PopulateList();
            SaveConfig();
        }
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        DebugLog.AlwaysLog($"PerAppProfilesForm closing. DialogResult = {DialogResult}");
        SaveConfig();
    }
}
