using System.Drawing;
using System.Windows.Forms;

namespace IndustrialGateway.Sim.UI
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlToolbar = new Panel();
            this.lblProfile = new Label();
            this.cmbProfile = new ComboBox();
            this.btnBuild = new Button();
            this.btnStart = new Button();
            this.btnStop = new Button();
            this.btnApi = new Button();
            this.splitOuter = new SplitContainer();
            this.dgvServices = new DataGridView();
            this.splitRight = new SplitContainer();
            this.lblLog = new Label();
            this.rtbLog = new RichTextBox();
            this.lblApi = new Label();
            this.txtApi = new TextBox();
            this.statusStrip = new StatusStrip();
            this.lblStatus = new ToolStripStatusLabel();
            this.tmRefresh = new Timer(this.components);

            this.SuspendLayout();

            // 工具栏
            this.pnlToolbar.Dock = DockStyle.Top;
            this.pnlToolbar.Height = 52;
            this.pnlToolbar.BackColor = Color.FromArgb(246, 248, 251);
            this.pnlToolbar.Padding = new Padding(10, 10, 10, 8);

            this.lblProfile.Text = "运行模式：";
            this.lblProfile.Location = new Point(12, 15);
            this.lblProfile.AutoSize = true;

            this.cmbProfile.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbProfile.Items.AddRange(new object[] {
                "Linux 容器等价 (.NET 8)",
                "Windows 容器等价 (.NET Framework 4.8)" });
            this.cmbProfile.SelectedIndex = 0;
            this.cmbProfile.Location = new Point(78, 11);
            this.cmbProfile.Size = new Size(250, 28);

            this.btnBuild.Text = "模拟构建分层";
            this.btnBuild.Location = new Point(344, 10);
            this.btnBuild.Size = new Size(110, 30);

            this.btnStart.Text = "启动全部";
            this.btnStart.Location = new Point(464, 10);
            this.btnStart.Size = new Size(96, 30);
            this.btnStart.BackColor = Color.FromArgb(0, 120, 215);
            this.btnStart.ForeColor = Color.White;
            this.btnStart.FlatStyle = FlatStyle.Flat;

            this.btnStop.Text = "停止全部";
            this.btnStop.Location = new Point(570, 10);
            this.btnStop.Size = new Size(96, 30);

            this.btnApi.Text = "测试 API";
            this.btnApi.Location = new Point(676, 10);
            this.btnApi.Size = new Size(96, 30);

            this.pnlToolbar.Controls.AddRange(new Control[] {
                this.lblProfile, this.cmbProfile, this.btnBuild,
                this.btnStart, this.btnStop, this.btnApi });

            // 主分割：上=服务状态表，下=日志与 API 返回
            this.splitOuter.Dock = DockStyle.Fill;
            this.splitOuter.Orientation = Orientation.Horizontal;
            this.splitOuter.SplitterDistance = 210;
            this.splitOuter.Panel1.Padding = new Padding(8, 8, 8, 4);
            this.splitOuter.Panel2.Padding = new Padding(8, 4, 8, 8);

            this.dgvServices.Dock = DockStyle.Fill;
            this.dgvServices.AllowUserToAddRows = false;
            this.dgvServices.AllowUserToDeleteRows = false;
            this.dgvServices.ReadOnly = true;
            this.dgvServices.RowHeadersVisible = false;
            this.dgvServices.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            this.dgvServices.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvServices.BackgroundColor = Color.White;
            this.dgvServices.BorderStyle = BorderStyle.FixedSingle;
            this.dgvServices.Columns.Add("Name", "服务");
            this.dgvServices.Columns.Add("ImageLabel", "镜像映射");
            this.dgvServices.Columns.Add("State", "状态");
            this.dgvServices.Columns.Add("Pid", "PID");
            this.dgvServices.Columns.Add("MemMb", "内存峰值(MB)");
            this.dgvServices.Columns.Add("Ports", "端口");
            this.dgvServices.Columns[0].FillWeight = 16;
            this.dgvServices.Columns[1].FillWeight = 40;
            this.dgvServices.Columns[2].FillWeight = 14;
            this.dgvServices.Columns[3].FillWeight = 10;
            this.dgvServices.Columns[4].FillWeight = 12;
            this.dgvServices.Columns[5].FillWeight = 16;
            this.splitOuter.Panel1.Controls.Add(this.dgvServices);

            this.splitRight.Dock = DockStyle.Fill;
            this.splitRight.Orientation = Orientation.Horizontal;
            this.splitRight.SplitterDistance = 320;
            this.splitRight.Panel1.Padding = new Padding(0, 0, 0, 6);
            this.splitRight.Panel2.Padding = new Padding(0, 6, 0, 0);

            this.lblLog.Dock = DockStyle.Top;
            this.lblLog.Text = "实时日志（等价于 docker compose logs -f）";
            this.lblLog.Height = 22;
            this.lblLog.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);

            this.rtbLog.Dock = DockStyle.Fill;
            this.rtbLog.ReadOnly = true;
            this.rtbLog.BackColor = Color.FromArgb(250, 250, 250);
            this.rtbLog.Font = new Font("Consolas", 9F);
            this.rtbLog.HideSelection = false;
            this.rtbLog.WordWrap = false;
            this.rtbLog.ScrollBars = RichTextBoxScrollBars.Both;
            this.splitRight.Panel1.Controls.Add(this.rtbLog);
            this.splitRight.Panel1.Controls.Add(this.lblLog);

            this.lblApi.Dock = DockStyle.Top;
            this.lblApi.Text = "API 返回（GET /api/telemetry/latest）";
            this.lblApi.Height = 22;
            this.lblApi.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);

            this.txtApi.Dock = DockStyle.Fill;
            this.txtApi.ReadOnly = true;
            this.txtApi.Multiline = true;
            this.txtApi.ScrollBars = ScrollBars.Both;
            this.txtApi.BackColor = Color.White;
            this.txtApi.Font = new Font("Consolas", 9F);
            this.splitRight.Panel2.Controls.Add(this.txtApi);
            this.splitRight.Panel2.Controls.Add(this.lblApi);

            this.splitOuter.Panel2.Controls.Add(this.splitRight);

            this.statusStrip.Items.Add(this.lblStatus);
            this.lblStatus.Text = "就绪：选择运行模式后点「启动全部」";

            this.tmRefresh.Interval = 2000;
            this.tmRefresh.Enabled = true;

            this.Controls.Add(this.splitOuter);
            this.Controls.Add(this.pnlToolbar);
            this.Controls.Add(this.statusStrip);

            this.Text = "IndustrialGateway 本地容器模拟执行器（无需 Docker）";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(1080, 700);
            this.MinimumSize = new Size(800, 520);
            this.ResumeLayout(false);
        }

        private Panel pnlToolbar;
        private Label lblProfile;
        private ComboBox cmbProfile;
        private Button btnBuild;
        private Button btnStart;
        private Button btnStop;
        private Button btnApi;
        private SplitContainer splitOuter;
        private DataGridView dgvServices;
        private SplitContainer splitRight;
        private Label lblLog;
        private RichTextBox rtbLog;
        private Label lblApi;
        private TextBox txtApi;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblStatus;
        private Timer tmRefresh;
    }
}
