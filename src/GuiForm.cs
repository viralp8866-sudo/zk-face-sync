using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ZKFaceSync
{
    public class MainForm : Form
    {
        private TextBox txtSrcIp, txtSrcPort, txtSrcPwd;
        private ComboBox cmbTargetList;
        private TextBox txtTgtIp, txtTgtPort, txtTgtPwd;
        private Button btnTestSrc, btnTestTgt, btnPreview, btnSync, btnSaveConfig, btnOpenLogs, btnExportCsv;
        private Label lblStatSrcUsers, lblStatSrcFaces, lblStatTgtUsers, lblStatNew, lblStatUpdates, lblStatSkipped, lblStatSelected, lblStatCapacity;
        private ProgressBar progressBar;
        private Label lblProgress;
        private DataGridView gridView;
        private TextBox txtSearch;
        private ComboBox cmbFilterView;
        private Button btnSelectAllChanges, btnSelectOnlyNew, btnSelectOnlyUpdates, btnSelectAll, btnDeselectAll;
        private TextBox txtLog;

        private AppConfig _config;
        private StateStore _stateStore;
        private SyncEngine _syncEngine;

        private List<SyncPlanItem> _currentPlan = new List<SyncPlanItem>();
        private Dictionary<string, UserRecord> _sourceUserCache = new Dictionary<string, UserRecord>();

        public MainForm()
        {
            InitializeComponent();
            LoadApp();
        }
        private void InitializeComponent()
        {
            this.Text = "ZK Face Data Sync Bridge v0.3 (Easy Time Pro <-> Easy Cafeteria)";
            this.Size = new Size(1220, 840);
            this.MinimumSize = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            this.BackColor = Color.FromArgb(244, 246, 249);

            Panel pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(20, 35, 60),
                Padding = new Padding(15, 8, 15, 8)
            };
            Label lblTitle = new Label
            {
                Text = "ZK FACE DATA SYNC BRIDGE v0.3",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(15, 11),
                AutoSize = true
            };
            Label lblSubTitle = new Label
            {
                Text = "Source-of-Truth Biometric Face Synchronizer (Easy Time Pro  <->  Easy Cafeteria)",
                ForeColor = Color.FromArgb(170, 195, 230),
                Font = new Font("Segoe UI", 8.5F),
                Location = new Point(340, 15),
                AutoSize = true
            };
            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSubTitle);

            Panel pnlConn = new Panel
            {
                Dock = DockStyle.Top,
                Height = 122,
                Padding = new Padding(15, 4, 15, 4),
                BackColor = Color.FromArgb(244, 246, 249)
            };

            GroupBox grpSrc = new GroupBox
            {
                Text = "SOURCE DEVICE (Master / Easy Time Pro)",
                Location = new Point(15, 3),
                Size = new Size(540, 112),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 45, 70)
            };
            grpSrc.Controls.Add(new Label { Text = "IP Address:", Location = new Point(12, 26), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            txtSrcIp = new TextBox { Location = new Point(88, 23), Size = new Size(130, 23), Text = "10.205.37.19", Font = new Font("Segoe UI", 9F) };
            grpSrc.Controls.Add(txtSrcIp);

            grpSrc.Controls.Add(new Label { Text = "Port:", Location = new Point(230, 26), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            txtSrcPort = new TextBox { Location = new Point(265, 23), Size = new Size(55, 23), Text = "4370", Font = new Font("Segoe UI", 9F) };
            grpSrc.Controls.Add(txtSrcPort);

            grpSrc.Controls.Add(new Label { Text = "Password:", Location = new Point(12, 63), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            txtSrcPwd = new TextBox { Location = new Point(88, 60), Size = new Size(130, 23), Text = "0", PasswordChar = '*', Font = new Font("Segoe UI", 9F) };
            grpSrc.Controls.Add(txtSrcPwd);

            btnTestSrc = new Button
            {
                Text = "Test Source",
                Location = new Point(230, 58),
                Size = new Size(115, 28),
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.5F)
            };
            btnTestSrc.Click += BtnTestSrc_Click;
            grpSrc.Controls.Add(btnTestSrc);

            GroupBox grpTgt = new GroupBox
            {
                Text = "TARGET DEVICE (Slave / Easy Cafeteria Terminals)",
                Location = new Point(570, 3),
                Size = new Size(620, 112),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 45, 70)
            };

            grpTgt.Controls.Add(new Label { Text = "Terminal Preset:", Location = new Point(12, 26), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            cmbTargetList = new ComboBox { Location = new Point(115, 23), Size = new Size(160, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbTargetList.SelectedIndexChanged += CmbTargetList_SelectedIndexChanged;
            grpTgt.Controls.Add(cmbTargetList);

            grpTgt.Controls.Add(new Label { Text = "IP:", Location = new Point(290, 26), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            txtTgtIp = new TextBox { Location = new Point(315, 23), Size = new Size(110, 23), Text = "10.205.37.20", Font = new Font("Segoe UI", 9F) };
            grpTgt.Controls.Add(txtTgtIp);

            grpTgt.Controls.Add(new Label { Text = "Port:", Location = new Point(435, 26), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            txtTgtPort = new TextBox { Location = new Point(470, 23), Size = new Size(50, 23), Text = "4370", Font = new Font("Segoe UI", 9F) };
            grpTgt.Controls.Add(txtTgtPort);

            grpTgt.Controls.Add(new Label { Text = "Password:", Location = new Point(12, 63), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            txtTgtPwd = new TextBox { Location = new Point(115, 60), Size = new Size(95, 23), Text = "0", PasswordChar = '*', Font = new Font("Segoe UI", 9F) };
            grpTgt.Controls.Add(txtTgtPwd);

            btnTestTgt = new Button
            {
                Text = "Test Target",
                Location = new Point(220, 58),
                Size = new Size(105, 28),
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.5F)
            };
            btnTestTgt.Click += BtnTestTgt_Click;
            grpTgt.Controls.Add(btnTestTgt);

            btnSaveConfig = new Button
            {
                Text = "Save Config",
                Location = new Point(335, 58),
                Size = new Size(105, 28),
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8.5F)
            };
            btnSaveConfig.Click += BtnSaveConfig_Click;
            grpTgt.Controls.Add(btnSaveConfig);

            pnlConn.Controls.Add(grpSrc);
            pnlConn.Controls.Add(grpTgt);
            Panel pnlAction = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                Padding = new Padding(15, 5, 15, 5),
                BackColor = Color.FromArgb(235, 239, 245)
            };

            btnPreview = new Button
            {
                Text = "1. Compare & Preview Devices",
                Location = new Point(15, 10),
                Size = new Size(220, 40),
                BackColor = Color.FromArgb(0, 110, 220),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat
            };
            btnPreview.FlatAppearance.BorderSize = 0;
            btnPreview.Click += BtnPreview_Click;

            btnSync = new Button
            {
                Text = "2. Upload Selected to Target",
                Location = new Point(245, 10),
                Size = new Size(225, 40),
                BackColor = Color.FromArgb(16, 130, 65),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat,
                Enabled = false
            };
            btnSync.FlatAppearance.BorderSize = 0;
            btnSync.Click += BtnSync_Click;

            int badgeX = 480;
            lblStatSrcUsers = CreateBadgeLabel("Source: -", badgeX, 16, Color.FromArgb(45, 60, 80));
            badgeX += 105;
            lblStatSrcFaces = CreateBadgeLabel("Faces: -", badgeX, 16, Color.FromArgb(0, 100, 160));
            badgeX += 95;
            lblStatTgtUsers = CreateBadgeLabel("Target: -", badgeX, 16, Color.FromArgb(60, 60, 60));
            badgeX += 95;
            lblStatCapacity = CreateBadgeLabel("Memory: -", badgeX, 16, Color.FromArgb(130, 60, 180));
            badgeX += 120;
            lblStatNew = CreateBadgeLabel("New: -", badgeX, 16, Color.FromArgb(20, 120, 50));
            badgeX += 85;
            lblStatUpdates = CreateBadgeLabel("Updates: -", badgeX, 16, Color.FromArgb(180, 100, 0));
            badgeX += 95;
            lblStatSkipped = CreateBadgeLabel("Matched: -", badgeX, 16, Color.FromArgb(90, 90, 90));
            badgeX += 95;
            lblStatSelected = CreateBadgeLabel("Selected: 0", badgeX, 16, Color.FromArgb(15, 100, 170));

            pnlAction.Controls.Add(btnPreview);
            pnlAction.Controls.Add(btnSync);
            pnlAction.Controls.Add(lblStatSrcUsers);
            pnlAction.Controls.Add(lblStatSrcFaces);
            pnlAction.Controls.Add(lblStatTgtUsers);
            pnlAction.Controls.Add(lblStatCapacity);
            pnlAction.Controls.Add(lblStatNew);
            pnlAction.Controls.Add(lblStatUpdates);
            pnlAction.Controls.Add(lblStatSkipped);
            pnlAction.Controls.Add(lblStatSelected);

            Panel pnlProgress = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(15, 2, 15, 2),
                BackColor = Color.FromArgb(244, 246, 249)
            };
            progressBar = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 11,
                Style = ProgressBarStyle.Continuous
            };
            lblProgress = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 22,
                Text = "Ready. Click '1. Compare & Preview Devices' to inspect both machines and discover new users.",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 70, 100)
            };
            pnlProgress.Controls.Add(progressBar);
            pnlProgress.Controls.Add(lblProgress);

            Panel pnlToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(15, 4, 15, 4),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            Label lblSel = new Label { Text = "Select Upload Items:", Location = new Point(10, 10), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
            pnlToolbar.Controls.Add(lblSel);

            btnSelectAllChanges = new Button { Text = "Select All Changes", Location = new Point(135, 6), Size = new Size(125, 26), BackColor = Color.FromArgb(235, 245, 255), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            btnSelectAllChanges.Click += (s, e) => SetSelectionFilter(p => p.Action != ActionType.SkipUnchanged);
            pnlToolbar.Controls.Add(btnSelectAllChanges);

            btnSelectOnlyNew = new Button { Text = "Select Only New Users", Location = new Point(265, 6), Size = new Size(145, 26), BackColor = Color.FromArgb(235, 250, 238), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            btnSelectOnlyNew.Click += (s, e) => SetSelectionFilter(p => !p.TargetExists);
            pnlToolbar.Controls.Add(btnSelectOnlyNew);

            btnSelectOnlyUpdates = new Button { Text = "Select Face Updates", Location = new Point(415, 6), Size = new Size(135, 26), BackColor = Color.FromArgb(255, 248, 230), Font = new Font("Segoe UI", 8F, FontStyle.Bold) };
            btnSelectOnlyUpdates.Click += (s, e) => SetSelectionFilter(p => p.Action == ActionType.UpdateFace);
            pnlToolbar.Controls.Add(btnSelectOnlyUpdates);

            btnSelectAll = new Button { Text = "Check All", Location = new Point(555, 6), Size = new Size(70, 26), BackColor = Color.White, Font = new Font("Segoe UI", 8F) };
            btnSelectAll.Click += (s, e) => SetSelectionFilter(p => true);
            pnlToolbar.Controls.Add(btnSelectAll);

            btnDeselectAll = new Button { Text = "Uncheck All", Location = new Point(630, 6), Size = new Size(80, 26), BackColor = Color.White, Font = new Font("Segoe UI", 8F) };
            btnDeselectAll.Click += (s, e) => SetSelectionFilter(p => false);
            pnlToolbar.Controls.Add(btnDeselectAll);

            btnExportCsv = new Button
            {
                Text = "Export to Excel/CSV",
                Location = new Point(715, 6),
                Size = new Size(135, 26),
                BackColor = Color.FromArgb(230, 245, 235),
                ForeColor = Color.FromArgb(20, 100, 40),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnExportCsv.Click += BtnExportCsv_Click;
            pnlToolbar.Controls.Add(btnExportCsv);

            Label lblView = new Label { Text = "Filter:", Location = new Point(855, 10), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
            pnlToolbar.Controls.Add(lblView);

            cmbFilterView = new ComboBox { Location = new Point(895, 7), Size = new Size(130, 23), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbFilterView.Items.AddRange(new object[] { "Show All Users", "New Users Only", "Face Updates Only", "Selected Only", "Already Matched" });
            cmbFilterView.SelectedIndex = 0;
            cmbFilterView.SelectedIndexChanged += (s, e) => FilterGrid();
            pnlToolbar.Controls.Add(cmbFilterView);

            pnlToolbar.Controls.Add(new Label { Text = "Search:", Location = new Point(1030, 10), AutoSize = true, Font = new Font("Segoe UI", 8.5F) });
            txtSearch = new TextBox { Location = new Point(1080, 7), Size = new Size(110, 23) };
            txtSearch.TextChanged += (s, e) => FilterGrid();
            pnlToolbar.Controls.Add(txtSearch);
            gridView = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                RowTemplate = { Height = 25 }
            };
            gridView.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 45, 70);
            gridView.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            gridView.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            gridView.ColumnHeadersHeight = 32;

            DataGridViewCheckBoxColumn colChk = new DataGridViewCheckBoxColumn
            {
                Name = "ColSelect",
                HeaderText = "Upload",
                FillWeight = 25,
                ReadOnly = false
            };
            gridView.Columns.Add(colChk);

            gridView.Columns.Add("Id", "Employee ID");
            gridView.Columns.Add("Name", "Employee Name");
            gridView.Columns.Add("SrcFace", "Source Face");
            gridView.Columns.Add("TgtStatus", "Target Status");
            gridView.Columns.Add("TgtFace", "Target Face");
            gridView.Columns.Add("Action", "Planned Action");
            gridView.Columns.Add("Status", "Sync Status");
            gridView.Columns.Add("Details", "Details");

            gridView.Columns[1].FillWeight = 35;
            gridView.Columns[2].FillWeight = 70;
            gridView.Columns[3].FillWeight = 45;
            gridView.Columns[4].FillWeight = 55;
            gridView.Columns[5].FillWeight = 40;
            gridView.Columns[6].FillWeight = 85;
            gridView.Columns[7].FillWeight = 35;
            gridView.Columns[8].FillWeight = 70;

            for (int i = 1; i < gridView.Columns.Count; i++)
                gridView.Columns[i].ReadOnly = true;

            gridView.CellValueChanged += GridView_CellValueChanged;
            gridView.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (gridView.IsCurrentCellDirty)
                    gridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            Panel pnlGridWrapper = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(15, 4, 15, 4),
                BackColor = Color.FromArgb(244, 246, 249)
            };
            pnlGridWrapper.Controls.Add(gridView);

            Panel pnlLog = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 140,
                Padding = new Padding(15, 2, 15, 8),
                BackColor = Color.FromArgb(244, 246, 249)
            };
            
            Panel pnlLogHeader = new Panel { Dock = DockStyle.Top, Height = 26 };
            Label lblLogTitle = new Label
            {
                Text = "Activity & Audit Stream (logs/sync.log):",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 50, 70),
                Location = new Point(0, 4),
                AutoSize = true
            };
            btnOpenLogs = new Button
            {
                Text = "Open Logs Folder",
                Location = new Point(270, 0),
                Size = new Size(135, 24),
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI", 8F)
            };
            btnOpenLogs.Click += BtnOpenLogs_Click;
            pnlLogHeader.Controls.Add(lblLogTitle);
            pnlLogHeader.Controls.Add(btnOpenLogs);

            txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(25, 25, 25),
                ForeColor = Color.FromArgb(220, 230, 242),
                Font = new Font("Consolas", 8.5F)
            };
            pnlLog.Controls.Add(txtLog);
            pnlLog.Controls.Add(pnlLogHeader);

            this.Controls.Add(pnlGridWrapper);
            this.Controls.Add(pnlToolbar);
            this.Controls.Add(pnlProgress);
            this.Controls.Add(pnlAction);
            this.Controls.Add(pnlConn);
            this.Controls.Add(pnlHeader);
            this.Controls.Add(pnlLog);

            pnlHeader.BringToFront();
            pnlConn.BringToFront();
            pnlAction.BringToFront();
            pnlProgress.BringToFront();
            pnlToolbar.BringToFront();
            pnlGridWrapper.BringToFront();
            pnlLog.SendToBack();

            Logger.OnLogMessage += line =>
            {
                if (this.IsDisposed) return;
                this.BeginInvoke((Action)(() =>
                {
                    txtLog.AppendText(line + Environment.NewLine);
                }));
            };
        }
        private Label CreateBadgeLabel(string text, int x, int y, Color color)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = color,
                BackColor = Color.White,
                Padding = new Padding(4, 2, 4, 2),
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private void LoadApp()
        {
            _config = ConfigManager.Load("config.json");
            _stateStore = new StateStore("sync_state.json");
            _syncEngine = new SyncEngine(_config, _stateStore);

            txtSrcIp.Text = _config.Source.Ip;
            txtSrcPort.Text = _config.Source.Port.ToString();
            txtSrcPwd.Text = _config.Source.Password.ToString();

            PopulateTargetDropdown();

            _syncEngine.OnProgress += (cur, tot, msg) =>
            {
                if (this.IsDisposed) return;
                this.BeginInvoke((Action)(() =>
                {
                    progressBar.Maximum = tot > 0 ? tot : 100;
                    progressBar.Value = Math.Min(cur, progressBar.Maximum);
                    lblProgress.Text = msg;
                }));
            };

            _syncEngine.OnItemEvaluated += (planItem, summary, current, total) =>
            {
                if (this.IsDisposed) return;
                this.BeginInvoke((Action)(() =>
                {
                    AddPlanRowToGrid(planItem);

                    lblStatSrcUsers.Text = string.Format("Source: {0}", summary.SourceUserCount);
                    lblStatSrcFaces.Text = string.Format("Faces: {0}", summary.SourceFaceCount);
                    lblStatTgtUsers.Text = string.Format("Target: {0}", summary.TargetUserCount);
                    lblStatNew.Text = string.Format("New: {0}", summary.NewUsers);
                    lblStatUpdates.Text = string.Format("Updates: {0}", summary.UpdatedFaces);
                    lblStatSkipped.Text = string.Format("Matched: {0}", summary.Skipped);
                    lblStatSelected.Text = string.Format("Selected: {0}", summary.SelectedCount);
                }));
            };
        }

        private void PopulateTargetDropdown()
        {
            cmbTargetList.Items.Clear();
            if (_config.Targets != null && _config.Targets.Count > 0)
            {
                foreach (var t in _config.Targets)
                {
                    cmbTargetList.Items.Add(t);
                }
                cmbTargetList.SelectedIndex = 0;
            }
            else
            {
                var def = new TargetDeviceConfig { Name = "Cafeteria 1", Ip = _config.Target.Ip, Port = _config.Target.Port, Password = _config.Target.Password };
                cmbTargetList.Items.Add(def);
                cmbTargetList.SelectedIndex = 0;
            }
        }

        private void CmbTargetList_SelectedIndexChanged(object sender, EventArgs e)
        {
            var sel = cmbTargetList.SelectedItem as TargetDeviceConfig;
            if (sel != null)
            {
                txtTgtIp.Text = sel.Ip;
                txtTgtPort.Text = sel.Port.ToString();
                txtTgtPwd.Text = sel.Password.ToString();
            }
        }

        private void AddPlanRowToGrid(SyncPlanItem item)
        {
            string srcFaceStr = item.SourceHasFace ? string.Format("YES ({0}b)", item.SourceFaceLength) : "NO";
            string tgtStatusStr = !item.TargetExists ? "NOT IN TARGET (NEW)" : (item.TargetHasFace ? "PRESENT" : "MISSING FACE");
            string tgtFaceStr = !item.TargetExists ? "-" : (item.TargetHasFace ? string.Format("YES ({0}b)", item.TargetFaceLength) : "NONE");

            int rowIdx = gridView.Rows.Add(
                item.IsSelected,
                item.EnrollNumber,
                item.Name,
                srcFaceStr,
                tgtStatusStr,
                tgtFaceStr,
                item.ActionDescription,
                item.Status.ToString(),
                item.ResultDetails
            );

            var row = gridView.Rows[rowIdx];
            row.Tag = item;

            if (!item.TargetExists)
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(235, 252, 238);
                row.Cells[4].Style.ForeColor = Color.FromArgb(180, 30, 30);
                row.Cells[4].Style.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
            else if (item.Action == ActionType.UpdateFace)
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 230);
                row.Cells[4].Style.ForeColor = Color.FromArgb(170, 100, 0);
                row.Cells[4].Style.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }

            if (item.SourceHasFace)
            {
                row.Cells[3].Style.ForeColor = Color.FromArgb(0, 130, 50);
                row.Cells[3].Style.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
            else
            {
                row.Cells[3].Style.ForeColor = Color.Gray;
            }

            if (rowIdx > 0 && rowIdx % 5 == 0)
            {
                try { gridView.FirstDisplayedScrollingRowIndex = rowIdx; } catch { }
            }
        }

        private void GridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 0)
            {
                var row = gridView.Rows[e.RowIndex];
                var plan = row.Tag as SyncPlanItem;
                if (plan != null)
                {
                    plan.IsSelected = Convert.ToBoolean(row.Cells[0].Value);
                }
                UpdateSelectedCounter();
            }
        }

        private void SetSelectionFilter(Func<SyncPlanItem, bool> selector)
        {
            int selCount = 0;
            gridView.SuspendLayout();
            for (int i = 0; i < gridView.Rows.Count; i++)
            {
                var plan = gridView.Rows[i].Tag as SyncPlanItem;
                if (plan != null)
                {
                    bool shouldSelect = selector(plan);
                    plan.IsSelected = shouldSelect;
                    gridView.Rows[i].Cells[0].Value = shouldSelect;
                    if (shouldSelect) selCount++;
                }
            }
            gridView.ResumeLayout();
            UpdateSelectedCounter();
        }

        private void UpdateSelectedCounter()
        {
            int count = 0;
            foreach (var item in _currentPlan)
            {
                if (item.IsSelected) count++;
            }

            lblStatSelected.Text = string.Format("Selected: {0}", count);
            btnSync.Text = string.Format("2. Upload {0} Selected to Target", count);
            btnSync.Enabled = (count > 0);
        }

        private void FilterGrid()
        {
            string q = (txtSearch.Text ?? "").Trim().ToLower();
            int filterIdx = cmbFilterView.SelectedIndex;

            gridView.SuspendLayout();
            for (int i = 0; i < gridView.Rows.Count; i++)
            {
                var item = gridView.Rows[i].Tag as SyncPlanItem;
                if (item == null) continue;

                bool matchSearch = string.IsNullOrEmpty(q) ||
                    (item.EnrollNumber != null && item.EnrollNumber.ToLower().Contains(q)) ||
                    (item.Name != null && item.Name.ToLower().Contains(q));

                bool matchFilter = true;
                if (filterIdx == 1)
                    matchFilter = !item.TargetExists;
                else if (filterIdx == 2)
                    matchFilter = (item.Action == ActionType.UpdateFace);
                else if (filterIdx == 3)
                    matchFilter = item.IsSelected;
                else if (filterIdx == 4)
                    matchFilter = (item.Action == ActionType.SkipUnchanged);

                gridView.Rows[i].Visible = matchSearch && matchFilter;
            }
            gridView.ResumeLayout();
        }

        private void SaveConfigFromForm()
        {
            _config.Source.Ip = txtSrcIp.Text.Trim();
            int port;
            if (int.TryParse(txtSrcPort.Text.Trim(), out port)) _config.Source.Port = port;
            int pwd;
            if (int.TryParse(txtSrcPwd.Text.Trim(), out pwd)) _config.Source.Password = pwd;

            _config.Target.Ip = txtTgtIp.Text.Trim();
            if (int.TryParse(txtTgtPort.Text.Trim(), out port)) _config.Target.Port = port;
            if (int.TryParse(txtTgtPwd.Text.Trim(), out pwd)) _config.Target.Password = pwd;

            var sel = cmbTargetList.SelectedItem as TargetDeviceConfig;
            if (sel != null)
            {
                sel.Ip = _config.Target.Ip;
                sel.Port = _config.Target.Port;
                sel.Password = _config.Target.Password;
            }

            ConfigManager.Save(_config, "config.json");
        }

        private void BtnSaveConfig_Click(object sender, EventArgs e)
        {
            SaveConfigFromForm();
            MessageBox.Show("Configuration saved to config.json", "Config Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnOpenLogs_Click(object sender, EventArgs e)
        {
            try
            {
                string dir = Path.GetFullPath("logs");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to open logs folder: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            if (_currentPlan == null || _currentPlan.Count == 0)
            {
                MessageBox.Show("Please run '1. Compare & Preview Devices' first to load data before exporting.", "No Data to Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV Spreadsheet (*.csv)|*.csv|All Files (*.*)|*.*";
                sfd.FileName = string.Format("ZKFaceSync_Export_{0}.csv", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    bool ok = SyncEngine.ExportToCsv(_currentPlan, sfd.FileName);
                    if (ok)
                    {
                        var res = MessageBox.Show(string.Format("Successfully exported {0} records to:\n{1}\n\nWould you like to open the exported file now?", _currentPlan.Count, sfd.FileName),
                            "Export Successful", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                        if (res == DialogResult.Yes)
                        {
                            try { Process.Start(sfd.FileName); } catch { }
                        }
                    }
                }
            }
        }

        private void BtnTestSrc_Click(object sender, EventArgs e)
        {
            SaveConfigFromForm();
            btnTestSrc.Enabled = false;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                using (var dev = new ZKDevice())
                {
                    int err;
                    string errMsg;
                    bool ok = dev.Connect(_config.Source.Ip, _config.Source.Port, _config.Source.Password, out err, out errMsg);
                    DeviceCapacityInfo cap = null;
                    if (ok) dev.GetDeviceCapacity(out cap, out errMsg);

                    this.BeginInvoke((Action)(() =>
                    {
                        btnTestSrc.Enabled = true;
                        if (ok)
                        {
                            string capMsg = cap != null ? string.Format("\nCapacity: {0}/{1} Users | {2}/{3} Faces", cap.UserCount, cap.MaxUserCount, cap.FaceCount, cap.MaxFaceCount) : "";
                            MessageBox.Show(string.Format("Source Device Connected Successfully!\nIP: {0}:{1}{2}", _config.Source.Ip, _config.Source.Port, capMsg), "Source Online", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show(string.Format("Source Connection Failed!\nError: {0}", errMsg), "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }));
                }
            });
        }

        private void BtnTestTgt_Click(object sender, EventArgs e)
        {
            SaveConfigFromForm();
            btnTestTgt.Enabled = false;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                using (var dev = new ZKDevice())
                {
                    int err;
                    string errMsg;
                    bool ok = dev.Connect(_config.Target.Ip, _config.Target.Port, _config.Target.Password, out err, out errMsg);
                    DeviceCapacityInfo cap = null;
                    if (ok) dev.GetDeviceCapacity(out cap, out errMsg);

                    this.BeginInvoke((Action)(() =>
                    {
                        btnTestTgt.Enabled = true;
                        if (ok)
                        {
                            if (cap != null)
                            {
                                lblStatCapacity.Text = string.Format("Memory: {0}/{1} ({2}%)", cap.FaceCount, cap.MaxFaceCount, cap.FacePercentage);
                            }
                            string capMsg = cap != null ? string.Format("\nCapacity: {0}/{1} Users | {2}/{3} Faces ({4}% Used)", cap.UserCount, cap.MaxUserCount, cap.FaceCount, cap.MaxFaceCount, cap.FacePercentage) : "";
                            MessageBox.Show(string.Format("Target Device Connected Successfully!\nIP: {0}:{1}{2}", _config.Target.Ip, _config.Target.Port, capMsg), "Target Online", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show(string.Format("Target Connection Failed!\nError: {0}", errMsg), "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }));
                }
            });
        }

        private void BtnPreview_Click(object sender, EventArgs e)
        {
            SaveConfigFromForm();
            btnPreview.Enabled = false;
            btnSync.Enabled = false;
            gridView.Rows.Clear();
            _currentPlan.Clear();
            lblProgress.Text = "Connecting to both machines and scanning/comparing users in real time...";

            ThreadPool.QueueUserWorkItem(_ =>
            {
                using (var srcDev = new ZKDevice())
                using (var tgtDev = new ZKDevice())
                {
                    int err;
                    string errMsg;
                    if (!srcDev.Connect(_config.Source.Ip, _config.Source.Port, _config.Source.Password, out err, out errMsg))
                    {
                        this.BeginInvoke((Action)(() =>
                        {
                            btnPreview.Enabled = true;
                            lblProgress.Text = "Failed to connect to source.";
                            MessageBox.Show("Source connect error: " + errMsg, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                        return;
                    }

                    if (!tgtDev.Connect(_config.Target.Ip, _config.Target.Port, _config.Target.Password, out err, out errMsg))
                    {
                        this.BeginInvoke((Action)(() =>
                        {
                            btnPreview.Enabled = true;
                            lblProgress.Text = "Failed to connect to target.";
                            MessageBox.Show("Target connect error: " + errMsg, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                        return;
                    }

                    DeviceCapacityInfo cap;
                    if (tgtDev.GetDeviceCapacity(out cap, out errMsg))
                    {
                        this.BeginInvoke((Action)(() =>
                        {
                            lblStatCapacity.Text = string.Format("Memory: {0}/{1} ({2}%)", cap.FaceCount, cap.MaxFaceCount, cap.FacePercentage);
                        }));
                    }

                    List<SyncPlanItem> plan;
                    Dictionary<string, UserRecord> userCache;
                    SyncSummary sum;
                    string previewErr;

                    bool ok = _syncEngine.GeneratePreview(srcDev, tgtDev, out plan, out userCache, out sum, out previewErr);

                    if (ok)
                    {
                        _currentPlan = plan;
                        _sourceUserCache = userCache;
                    }

                    this.BeginInvoke((Action)(() =>
                    {
                        btnPreview.Enabled = true;
                        if (!ok)
                        {
                            lblProgress.Text = "Comparison failed.";
                            MessageBox.Show("Comparison failed: " + previewErr, "Preview Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        lblProgress.Text = string.Format("Comparison complete & saved to logs/dry_run_latest.log! New: {0} | Face Updates: {1} | Selected: {2}",
                            sum.NewUsers, sum.UpdatedFaces, sum.SelectedCount);

                        UpdateSelectedCounter();
                    }));
                }
            });
        }

        private void BtnSync_Click(object sender, EventArgs e)
        {
            int selectedCount = 0;
            int newCount = 0;
            int updateCount = 0;

            foreach (var item in _currentPlan)
            {
                if (item.IsSelected)
                {
                    selectedCount++;
                    if (!item.TargetExists) newCount++;
                    else if (item.Action == ActionType.UpdateFace) updateCount++;
                }
            }

            if (selectedCount == 0)
            {
                MessageBox.Show("Please select at least one user to upload to the target machine.", "No Items Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string confirmMsg = string.Format(
                "Are you sure you want to upload {0} selected user(s) to Target Machine ({1}:{2})?\n\n" +
                "- New Users to create: {3}\n" +
                "- Face Updates to apply: {4}\n\n" +
                "Only employee profiles and biometric face templates will be created/updated.",
                selectedCount, _config.Target.Ip, _config.Target.Port, newCount, updateCount);

            var dr = MessageBox.Show(confirmMsg, "Confirm Upload to Target Machine", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dr != DialogResult.Yes) return;

            btnPreview.Enabled = false;
            btnSync.Enabled = false;
            lblProgress.Text = "Uploading selected users to target machine & verifying in real-time...";

            ThreadPool.QueueUserWorkItem(_ =>
            {
                using (var srcDev = new ZKDevice())
                using (var tgtDev = new ZKDevice())
                {
                    int err;
                    string errMsg;
                    if (!srcDev.Connect(_config.Source.Ip, _config.Source.Port, _config.Source.Password, out err, out errMsg))
                    {
                        this.BeginInvoke((Action)(() =>
                        {
                            btnPreview.Enabled = true;
                            btnSync.Enabled = true;
                            MessageBox.Show("Source connect error: " + errMsg, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                        return;
                    }

                    if (!tgtDev.Connect(_config.Target.Ip, _config.Target.Port, _config.Target.Password, out err, out errMsg))
                    {
                        this.BeginInvoke((Action)(() =>
                        {
                            btnPreview.Enabled = true;
                            btnSync.Enabled = true;
                            MessageBox.Show("Target connect error: " + errMsg, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                        return;
                    }

                    SyncSummary finalSum;
                    bool ok = _syncEngine.ExecuteSync(_currentPlan, srcDev, tgtDev, _sourceUserCache, out finalSum);

                    this.BeginInvoke((Action)(() =>
                    {
                        btnPreview.Enabled = true;
                        btnSync.Enabled = true;

                        for (int i = 0; i < _currentPlan.Count && i < gridView.Rows.Count; i++)
                        {
                            var item = _currentPlan[i];
                            string statusText = item.IsVerified ? "VERIFIED" : item.Status.ToString();
                            gridView.Rows[i].Cells[7].Value = statusText;
                            gridView.Rows[i].Cells[8].Value = item.ResultDetails;

                            if (item.IsVerified)
                            {
                                gridView.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(220, 255, 230);
                                gridView.Rows[i].Cells[7].Style.ForeColor = Color.FromArgb(0, 120, 40);
                                gridView.Rows[i].Cells[7].Style.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                            }
                            else if (item.Status == SyncItemStatus.Success)
                            {
                                gridView.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(235, 255, 240);
                            }
                            else if (item.Status == SyncItemStatus.Failed)
                            {
                                gridView.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
                            }
                        }

                        lblProgress.Text = string.Format("UPLOAD & VERIFY FINISHED: {0} Transferred, {1} 100% Verified, {2} Errors.",
                            finalSum.Transferred, finalSum.VerifiedCount, finalSum.Errors);

                        MessageBox.Show(
                            string.Format("Upload to Target Machine Complete!\n\nUsers Transferred: {0}\n100% Verified on Target: {1}\nNew Users Created: {2}\nFaces Updated: {3}\nErrors: {4}",
                                finalSum.Transferred, finalSum.VerifiedCount, finalSum.NewUsers, finalSum.UpdatedFaces, finalSum.Errors),
                            "Sync & Verification Complete", MessageBoxButtons.OK,
                            finalSum.Errors > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                    }));
                }
            });
        }
    }
}
