using System;
using System.Data;
using System.Windows.Forms;
using IndustrialGateway.BLL.Services;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.UI
{
    /// <summary>
    /// WinForms 上位机监控界面：直接复用同一套 BLL / DAL 三层代码。
    /// </summary>
    public partial class MainForm : Form
    {
        private CollectorHostService _service;

        public MainForm()
        {
            InitializeComponent();
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            if (_service != null && _service.Running) return;
            try
            {
                string mode, message;
                _service = GatewayRuntime.Create(out mode, out message);
                _service.Start();
                lblStatus.Text = "运行中 · " + mode;
                statusLabel.Text = message;
                btnStart.Enabled = false;
                btnStop.Enabled = true;
                uiTimer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "启动失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            uiTimer.Stop();
            if (_service != null)
            {
                _service.Dispose();
                _service = null;
            }
            lblStatus.Text = "已停止";
            statusLabel.Text = "采集服务已停止";
            btnStart.Enabled = true;
            btnStop.Enabled = false;
        }

        private void btnQuery_Click(object sender, EventArgs e)
        {
            if (_service == null) { MessageBox.Show(this, "请先启动采集"); return; }
            var records = _service.QueryHistory(null, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow, 200);
            var table = new DataTable();
            table.Columns.Add("时间(UTC)", typeof(string));
            table.Columns.Add("设备", typeof(string));
            table.Columns.Add("点位", typeof(string));
            table.Columns.Add("数值", typeof(double));
            table.Columns.Add("单位", typeof(string));
            table.Columns.Add("质量", typeof(string));
            foreach (var r in records)
                table.Rows.Add(r.TimestampUtc.ToString("HH:mm:ss.fff"), r.DeviceId,
                    r.PointName, r.Value, r.Unit, r.Quality);
            dgvHistory.DataSource = table;
            tabs.SelectedTab = tabHistory;
            statusLabel.Text = "查询到 " + records.Count + " 条历史记录";
        }

        private void uiTimer_Tick(object sender, EventArgs e)
        {
            if (_service == null) return;
            try
            {
                GatewayStatus st = _service.GetStatus();

                var deviceTable = new DataTable();
                deviceTable.Columns.Add("设备ID", typeof(string));
                deviceTable.Columns.Add("名称", typeof(string));
                deviceTable.Columns.Add("协议", typeof(string));
                deviceTable.Columns.Add("启用", typeof(bool));
                deviceTable.Columns.Add("成功次数", typeof(int));
                deviceTable.Columns.Add("最近错误", typeof(string));
                foreach (var d in st.Devices)
                    deviceTable.Rows.Add(d.DeviceId, d.DeviceName, d.Protocol,
                        d.Enabled, d.SuccessCount, d.LastError ?? "");
                dgvDevices.DataSource = deviceTable;

                var liveTable = new DataTable();
                liveTable.Columns.Add("设备ID", typeof(string));
                liveTable.Columns.Add("点位", typeof(string));
                liveTable.Columns.Add("数值", typeof(double));
                liveTable.Columns.Add("单位", typeof(string));
                liveTable.Columns.Add("质量", typeof(string));
                liveTable.Columns.Add("时间(UTC)", typeof(string));
                foreach (var p in _service.GetLatest())
                    liveTable.Rows.Add(p.DeviceId, p.PointName, p.Value, p.Unit,
                        p.Quality, p.TimestampUtc.ToString("HH:mm:ss"));
                dgvLive.DataSource = liveTable;

                var runtimeTable = new DataTable();
                runtimeTable.Columns.Add("项", typeof(string));
                runtimeTable.Columns.Add("值", typeof(string));
                runtimeTable.Rows.Add("网关ID", st.GatewayId);
                runtimeTable.Rows.Add("启动时间(UTC)", st.StartedAtUtc.ToString("yyyy-MM-dd HH:mm:ss"));
                runtimeTable.Rows.Add("仓储模式", st.DatabaseMode);
                runtimeTable.Rows.Add("累计点位数", st.TotalPointsCollected);
                runtimeTable.Rows.Add("累计错误数", st.ErrorCount);
                dgvRuntime.DataSource = runtimeTable;

                statusLabel.Text = "累计点位 " + st.TotalPointsCollected + "，错误 " + st.ErrorCount;
            }
            catch (Exception ex)
            {
                statusLabel.Text = "刷新异常：" + ex.Message;
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            uiTimer.Stop();
            if (_service != null) _service.Dispose();
        }
    }
}
