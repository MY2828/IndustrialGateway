using System;
using System.Drawing;
using System.Windows.Forms;
using IndustrialGateway.Sim.BLL;
using IndustrialGateway.Sim.Model;

namespace IndustrialGateway.Sim.UI
{
    public partial class MainForm : Form
    {
        private ComposeSimulator _sim;

        public MainForm()
        {
            InitializeComponent();
            btnStart.Click += BtnStart_Click;
            btnStop.Click += BtnStop_Click;
            btnBuild.Click += BtnBuild_Click;
            btnApi.Click += BtnApi_Click;
            tmRefresh.Tick += TmRefresh_Tick;
            FormClosing += MainForm_FormClosing;
            Load += MainForm_Load;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            lblStatus.Text = "工程根目录: " + ComposeSimulator.FindGatewayRoot();
            AppendLog("SYS", "准备就绪。本机不依赖 Docker：用多进程 + Job Object 模拟容器隔离、共享卷与 compose 编排。");
        }

        private void BtnBuild_Click(object sender, EventArgs e)
        {
            SimProfile profile = CurrentProfile();
            foreach (string line in DockerfileSimulator.Describe(profile, ComposeSimulator.FindGatewayRoot()))
                AppendLog("BUILD", line);
            lblStatus.Text = "已完成 Dockerfile 分层构建推演";
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            try
            {
                if (_sim != null) _sim.Dispose();
                _sim = new ComposeSimulator(CurrentProfile(), ComposeSimulator.FindGatewayRoot());
                _sim.LogReceived += Sim_LogReceived;
                _sim.StateChanged += Sim_StateChanged;
                _sim.StartAll();
                btnStart.Enabled = false;
                btnStop.Enabled = true;
                RefreshGrid();
                lblStatus.Text = "已启动，共享卷目录: " + _sim.VolumeDir;
            }
            catch (Exception ex)
            {
                AppendLog("ERR", ex.Message);
                lblStatus.Text = "启动失败: " + ex.Message;
            }
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            if (_sim == null) return;
            _sim.StopAll();
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            lblStatus.Text = "已停止全部模拟服务";
        }

        private void BtnApi_Click(object sender, EventArgs e)
        {
            if (_sim == null)
            {
                txtApi.Text = "请先点「启动全部」";
                return;
            }
            try
            {
                txtApi.Text = _sim.GetLatestTelemetry();
                lblStatus.Text = "GET /api/telemetry/latest 调用成功";
            }
            catch (Exception ex)
            {
                txtApi.Text = "[调用失败] " + ex.Message;
            }
        }

        private void TmRefresh_Tick(object sender, EventArgs e)
        {
            RefreshGrid();
        }

        private void Sim_StateChanged()
        {
            if (IsDisposed) return;
            try { BeginInvoke(new Action(RefreshGrid)); }
            catch (Exception) { }
        }

        private void Sim_LogReceived(SimLogEntry entry)
        {
            if (IsDisposed) return;
            try { BeginInvoke(new Action<SimLogEntry>(AppendLogEntry), entry); }
            catch (Exception) { }
        }

        private void AppendLogEntry(SimLogEntry entry)
        {
            AppendLog(entry.Service + "/" + entry.Level, entry.Text, entry.Level);
        }

        private void AppendLog(string tag, string text, string level = "INFO")
        {
            if (rtbLog.InvokeRequired)
            {
                try { BeginInvoke(new Action<string, string, string>(AppendLog), tag, text, level); }
                catch (Exception) { }
                return;
            }
            if (rtbLog.Lines.Length > 1500)
                rtbLog.Select(0, rtbLog.GetFirstCharIndexFromLine(300));
            Color color = level == "ERR" ? Color.Firebrick
                : level == "WARN" ? Color.DarkOrange
                : tag == "compose" || tag == "BUILD" || tag == "SYS" ? Color.FromArgb(0, 100, 180)
                : Color.FromArgb(40, 40, 40);
            rtbLog.SelectionColor = color;
            rtbLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] [" + tag + "] " + text + Environment.NewLine);
            rtbLog.ScrollToCaret();
        }

        private void RefreshGrid()
        {
            if (_sim == null) return;
            var states = _sim.GetStates();
            if (dgvServices.Rows.Count != states.Count)
            {
                dgvServices.Rows.Clear();
                foreach (var st in states) dgvServices.Rows.Add();
            }
            for (int i = 0; i < states.Count; i++)
            {
                var st = states[i];
                var row = dgvServices.Rows[i];
                row.Cells[0].Value = st.Name;
                row.Cells[1].Value = st.ImageLabel;
                row.Cells[2].Value = st.State.ToString();
                row.Cells[3].Value = st.Pid;
                row.Cells[4].Value = (st.MemoryPeakBytes / 1024.0 / 1024.0).ToString("F1");
                row.Cells[5].Value = st.HostPort > 0 ? "127.0.0.1:" + st.HostPort : "-";
                row.DefaultCellStyle.BackColor = st.State == ServiceState.Running
                    ? Color.FromArgb(232, 248, 236)
                    : st.State == ServiceState.Failed || st.State == ServiceState.Unhealthy
                        ? Color.FromArgb(255, 235, 232)
                        : Color.White;
            }
        }

        private SimProfile CurrentProfile()
        {
            return cmbProfile.SelectedIndex == 1 ? SimProfile.Windows : SimProfile.Linux;
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_sim != null) _sim.Dispose();
        }
    }
}
