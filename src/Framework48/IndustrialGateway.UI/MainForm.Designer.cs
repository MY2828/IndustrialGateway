namespace IndustrialGateway.UI
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.ToolStrip toolStrip;
        private System.Windows.Forms.ToolStripButton btnStart;
        private System.Windows.Forms.ToolStripButton btnStop;
        private System.Windows.Forms.ToolStripButton btnQuery;
        private System.Windows.Forms.ToolStripLabel lblStatus;
        private System.Windows.Forms.DataGridView dgvDevices;
        private System.Windows.Forms.TabControl tabs;
        private System.Windows.Forms.TabPage tabLive;
        private System.Windows.Forms.TabPage tabHistory;
        private System.Windows.Forms.TabPage tabRuntime;
        private System.Windows.Forms.DataGridView dgvLive;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.DataGridView dgvRuntime;
        private System.Windows.Forms.Timer uiTimer;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel statusLabel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.toolStrip = new System.Windows.Forms.ToolStrip();
            this.btnStart = new System.Windows.Forms.ToolStripButton();
            this.btnStop = new System.Windows.Forms.ToolStripButton();
            this.btnQuery = new System.Windows.Forms.ToolStripButton();
            this.lblStatus = new System.Windows.Forms.ToolStripLabel();
            this.dgvDevices = new System.Windows.Forms.DataGridView();
            this.tabs = new System.Windows.Forms.TabControl();
            this.tabLive = new System.Windows.Forms.TabPage();
            this.dgvLive = new System.Windows.Forms.DataGridView();
            this.tabHistory = new System.Windows.Forms.TabPage();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.tabRuntime = new System.Windows.Forms.TabPage();
            this.dgvRuntime = new System.Windows.Forms.DataGridView();
            this.uiTimer = new System.Windows.Forms.Timer(this.components);
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDevices)).BeginInit();
            this.tabs.SuspendLayout();
            this.tabLive.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLive)).BeginInit();
            this.tabHistory.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            this.tabRuntime.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRuntime)).BeginInit();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            // 
            // toolStrip
            // 
            this.toolStrip.ImageScalingSize = new System.Drawing.Size(24, 24);
            this.toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.btnStart,
            this.btnStop,
            this.btnQuery,
            this.lblStatus});
            this.toolStrip.Location = new System.Drawing.Point(0, 0);
            this.toolStrip.Name = "toolStrip";
            this.toolStrip.Size = new System.Drawing.Size(980, 33);
            this.toolStrip.TabIndex = 2;
            // 
            // btnStart
            // 
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(86, 28);
            this.btnStart.Text = "启动采集";
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            // 
            // btnStop
            // 
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(86, 28);
            this.btnStop.Text = "停止采集";
            this.btnStop.Click += new System.EventHandler(this.btnStop_Click);
            // 
            // btnQuery
            // 
            this.btnQuery.Name = "btnQuery";
            this.btnQuery.Size = new System.Drawing.Size(86, 28);
            this.btnQuery.Text = "查询历史";
            this.btnQuery.Click += new System.EventHandler(this.btnQuery_Click);
            // 
            // lblStatus
            // 
            this.lblStatus.ForeColor = System.Drawing.Color.DarkSlateGray;
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(64, 28);
            this.lblStatus.Text = "未启动";
            // 
            // dgvDevices
            // 
            this.dgvDevices.AllowUserToAddRows = false;
            this.dgvDevices.AllowUserToDeleteRows = false;
            this.dgvDevices.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvDevices.ColumnHeadersHeight = 34;
            this.dgvDevices.Dock = System.Windows.Forms.DockStyle.Top;
            this.dgvDevices.Location = new System.Drawing.Point(0, 33);
            this.dgvDevices.Name = "dgvDevices";
            this.dgvDevices.ReadOnly = true;
            this.dgvDevices.RowHeadersWidth = 62;
            this.dgvDevices.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvDevices.Size = new System.Drawing.Size(980, 190);
            this.dgvDevices.TabIndex = 1;
            // 
            // tabs
            // 
            this.tabs.Controls.Add(this.tabLive);
            this.tabs.Controls.Add(this.tabHistory);
            this.tabs.Controls.Add(this.tabRuntime);
            this.tabs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabs.Location = new System.Drawing.Point(0, 223);
            this.tabs.Name = "tabs";
            this.tabs.SelectedIndex = 0;
            this.tabs.Size = new System.Drawing.Size(980, 383);
            this.tabs.TabIndex = 0;
            // 
            // tabLive
            // 
            this.tabLive.Controls.Add(this.dgvLive);
            this.tabLive.Location = new System.Drawing.Point(4, 28);
            this.tabLive.Name = "tabLive";
            this.tabLive.Size = new System.Drawing.Size(972, 351);
            this.tabLive.TabIndex = 0;
            this.tabLive.Text = "实时点位";
            // 
            // dgvLive
            // 
            this.dgvLive.AllowUserToAddRows = false;
            this.dgvLive.AllowUserToDeleteRows = false;
            this.dgvLive.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvLive.ColumnHeadersHeight = 34;
            this.dgvLive.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvLive.Location = new System.Drawing.Point(0, 0);
            this.dgvLive.Name = "dgvLive";
            this.dgvLive.ReadOnly = true;
            this.dgvLive.RowHeadersWidth = 62;
            this.dgvLive.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvLive.Size = new System.Drawing.Size(972, 351);
            this.dgvLive.TabIndex = 0;
            // 
            // tabHistory
            // 
            this.tabHistory.Controls.Add(this.dgvHistory);
            this.tabHistory.Location = new System.Drawing.Point(4, 28);
            this.tabHistory.Name = "tabHistory";
            this.tabHistory.Size = new System.Drawing.Size(972, 351);
            this.tabHistory.TabIndex = 1;
            this.tabHistory.Text = "历史记录";
            // 
            // dgvHistory
            // 
            this.dgvHistory.AllowUserToAddRows = false;
            this.dgvHistory.AllowUserToDeleteRows = false;
            this.dgvHistory.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvHistory.ColumnHeadersHeight = 34;
            this.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHistory.Location = new System.Drawing.Point(0, 0);
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.ReadOnly = true;
            this.dgvHistory.RowHeadersWidth = 62;
            this.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHistory.Size = new System.Drawing.Size(972, 351);
            this.dgvHistory.TabIndex = 0;
            // 
            // tabRuntime
            // 
            this.tabRuntime.Controls.Add(this.dgvRuntime);
            this.tabRuntime.Location = new System.Drawing.Point(4, 28);
            this.tabRuntime.Name = "tabRuntime";
            this.tabRuntime.Size = new System.Drawing.Size(972, 351);
            this.tabRuntime.TabIndex = 2;
            this.tabRuntime.Text = "运行状态";
            // 
            // dgvRuntime
            // 
            this.dgvRuntime.AllowUserToAddRows = false;
            this.dgvRuntime.AllowUserToDeleteRows = false;
            this.dgvRuntime.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvRuntime.ColumnHeadersHeight = 34;
            this.dgvRuntime.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvRuntime.Location = new System.Drawing.Point(0, 0);
            this.dgvRuntime.Name = "dgvRuntime";
            this.dgvRuntime.ReadOnly = true;
            this.dgvRuntime.RowHeadersWidth = 62;
            this.dgvRuntime.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvRuntime.Size = new System.Drawing.Size(972, 351);
            this.dgvRuntime.TabIndex = 0;
            // 
            // uiTimer
            // 
            this.uiTimer.Interval = 1000;
            this.uiTimer.Tick += new System.EventHandler(this.uiTimer_Tick);
            // 
            // statusStrip
            // 
            this.statusStrip.ImageScalingSize = new System.Drawing.Size(24, 24);
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.statusLabel});
            this.statusStrip.Location = new System.Drawing.Point(0, 606);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(980, 31);
            this.statusStrip.TabIndex = 3;
            // 
            // statusLabel
            // 
            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new System.Drawing.Size(46, 24);
            this.statusLabel.Text = "就绪";
            // 
            // MainForm
            // 
            this.ClientSize = new System.Drawing.Size(980, 637);
            this.Controls.Add(this.tabs);
            this.Controls.Add(this.dgvDevices);
            this.Controls.Add(this.toolStrip);
            this.Controls.Add(this.statusStrip);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "工业数据采集网关（.NET Framework 4.8 / WinForms）";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.toolStrip.ResumeLayout(false);
            this.toolStrip.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDevices)).EndInit();
            this.tabs.ResumeLayout(false);
            this.tabLive.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvLive)).EndInit();
            this.tabHistory.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            this.tabRuntime.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvRuntime)).EndInit();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}
