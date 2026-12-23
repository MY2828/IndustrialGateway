using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using Newtonsoft.Json.Linq;

namespace IndustrialGateway.DAL.Collectors
{
    /// <summary>
    /// MQTT 订阅采集器：后台异步接收消息并缓存每个点位的最新值，
    /// Read() 返回缓存快照，从而与轮询型协议统一到同一个接口。
    /// 支持两种负载：{"Temperature":23.5,"Pressure":0.62} 或纯数值 23.5。
    /// </summary>
    public class MqttCollector : IDataSourceCollector
    {
        private IMqttClient _client;
        private readonly ConcurrentDictionary<string, TelemetryPoint> _latest =
            new ConcurrentDictionary<string, TelemetryPoint>();
        private DeviceConfig _device;

        public ProtocolType Protocol { get { return ProtocolType.Mqtt; } }

        public void Open(DeviceConfig device)
        {
            Close();
            _device = device;
            _latest.Clear();

            _client = new MqttFactory().CreateMqttClient();
            _client.ApplicationMessageReceivedAsync += OnMessageReceived;

            string host = string.IsNullOrWhiteSpace(device.Host) ? "127.0.0.1" : device.Host;
            int port = device.Port > 0 ? device.Port : 1883;
            var options = new MqttClientOptionsBuilder()
                .WithTcpServer(host, port)
                .WithClientId(string.IsNullOrWhiteSpace(device.MqttClientId) ? "IndustrialGateway" : device.MqttClientId)
                .WithCleanSession(true)
                .Build();

            _client.ConnectAsync(options, CancellationToken.None).GetAwaiter().GetResult();

            string topic = string.IsNullOrWhiteSpace(device.Topic) ? "factory/#" : device.Topic;
            var subOptions = new MqttClientSubscribeOptionsBuilder()
                .WithTopicFilter(f => f.WithTopic(topic).WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtMostOnce))
                .Build();
            _client.SubscribeAsync(subOptions, CancellationToken.None).GetAwaiter().GetResult();
        }

        private Task OnMessageReceived(MqttApplicationMessageReceivedEventArgs e)
        {
            try
            {
                string topic = e.ApplicationMessage.Topic;
                string payload = e.ApplicationMessage.ConvertPayloadToString();
                DateTime now = DateTime.UtcNow;
                var parsed = new List<TelemetryPoint>();

                if (string.IsNullOrWhiteSpace(payload)) return Task.CompletedTask;

                string trimmed = payload.Trim();
                if (trimmed.StartsWith("{", StringComparison.Ordinal))
                {
                    JObject obj = JObject.Parse(trimmed);
                    foreach (var prop in obj.Properties())
                    {
                        double val;
                        if (double.TryParse(prop.Value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                            parsed.Add(MakePoint(topic, prop.Name, val, now));
                    }
                }
                else
                {
                    double val;
                    if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                    {
                        string pointName = topic.Substring(topic.LastIndexOf('/') + 1);
                        parsed.Add(MakePoint(topic, pointName, val, now));
                    }
                }

                foreach (var p in parsed)
                    _latest[p.DeviceId + "|" + p.PointName] = p;
            }
            catch (Exception)
            {
                // 忽略单条格式异常的 MQTT 消息，避免回调中断订阅
            }
            return Task.CompletedTask;
        }

        private TelemetryPoint MakePoint(string topic, string pointName, double value, DateTime ts)
        {
            string unit = "";
            string deviceId = _device != null ? _device.Id : "MQTT";
            string deviceName = _device != null ? _device.Name : "MQTT";
            if (_device != null && _device.Units != null)
                _device.Units.TryGetValue(pointName, out unit);
            return new TelemetryPoint
            {
                DeviceId = string.IsNullOrEmpty(deviceId) ? "MQTT" : deviceId,
                DeviceName = string.IsNullOrEmpty(deviceName) ? topic : deviceName,
                PointName = pointName,
                Value = value,
                Unit = unit ?? "",
                Quality = "Good",
                TimestampUtc = ts
            };
        }

        public IList<TelemetryPoint> Read(DeviceConfig device)
        {
            var snapshot = new List<TelemetryPoint>();
            foreach (var kv in _latest)
                snapshot.Add(kv.Value);
            return snapshot;
        }

        public void Close()
        {
            if (_client != null)
            {
                _client.ApplicationMessageReceivedAsync -= OnMessageReceived;
                try
                {
                    if (_client.IsConnected)
                        _client.DisconnectAsync(new MqttClientDisconnectOptionsBuilder().Build(), CancellationToken.None)
                            .GetAwaiter().GetResult();
                }
                catch (Exception) { }
                _client.Dispose();
                _client = null;
            }
        }

        public void Dispose() { Close(); }
    }
}
