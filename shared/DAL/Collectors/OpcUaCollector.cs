using System;
using System.Collections.Generic;
using System.IO;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;
using Opc.Ua;
using Opc.Ua.Client;

namespace IndustrialGateway.DAL.Collectors
{
    /// <summary>
    /// OPC UA 采集器：建立匿名安全会话后逐个读取配置的 NodeId。
    /// 生产环境请改为证书 + 用户名鉴权，并固定受信任证书存储。
    /// </summary>
    public class OpcUaCollector : IDataSourceCollector
    {
        private Session _session;
        private ApplicationConfiguration _config;

        public ProtocolType Protocol { get { return ProtocolType.OpcUa; } }

        public void Open(DeviceConfig device)
        {
            Close();
            string certRoot = Path.Combine(Path.GetTempPath(), "IndustrialGateway", "OpcUaCerts");
            Directory.CreateDirectory(certRoot);

            _config = new ApplicationConfiguration
            {
                ApplicationName = "IndustrialGateway",
                ApplicationUri = "urn:" + Environment.MachineName + ":IndustrialGateway",
                ApplicationType = ApplicationType.Client,
                SecurityConfiguration = new SecurityConfiguration
                {
                    ApplicationCertificate = new CertificateIdentifier
                    {
                        StoreType = "Directory",
                        StorePath = Path.Combine(certRoot, "Own"),
                        SubjectName = "IndustrialGateway"
                    },
                    TrustedPeerCertificates = new CertificateTrustList
                    {
                        StoreType = "Directory",
                        StorePath = Path.Combine(certRoot, "TrustedPeer")
                    },
                    TrustedIssuerCertificates = new CertificateTrustList
                    {
                        StoreType = "Directory",
                        StorePath = Path.Combine(certRoot, "TrustedIssuer")
                    },
                    RejectedCertificateStore = new CertificateTrustList
                    {
                        StoreType = "Directory",
                        StorePath = Path.Combine(certRoot, "Rejected")
                    },
                    AutoAcceptUntrustedCertificates = true,
                    AddAppCertToTrustedStore = true
                },
                TransportConfigurations = new TransportConfigurationCollection(),
                TransportQuotas = new TransportQuotas { OperationTimeout = 15000 },
                ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60000 }
            };

            _config.Validate(ApplicationType.Client).GetAwaiter().GetResult();
            _config.CertificateValidator.CertificateValidation += (sender, e) => { e.Accept = true; };

            int port = device.Port > 0 ? device.Port : 4840;
            string url = "opc.tcp://" + (string.IsNullOrWhiteSpace(device.Host) ? "127.0.0.1" : device.Host)
                + ":" + port.ToString() + "/UA/Server";

            EndpointDescription endpoint = CoreClientUtils.SelectEndpoint(_config, url, false);
            EndpointConfiguration endpointConfig = EndpointConfiguration.Create(_config);
            var configuredEndpoint = new ConfiguredEndpoint(null, endpoint, endpointConfig);

            _session = Session.Create(
                _config,
                configuredEndpoint,
                false,
                "IndustrialGateway",
                60000,
                new UserIdentity(new AnonymousIdentityToken()),
                null).GetAwaiter().GetResult();
        }

        public IList<TelemetryPoint> Read(DeviceConfig device)
        {
            if (_session == null || !_session.Connected) Open(device);
            var points = new List<TelemetryPoint>();
            DateTime now = DateTime.UtcNow;

            if (device.NodeIds == null) return points;

            foreach (string nodeString in device.NodeIds)
            {
                if (string.IsNullOrWhiteSpace(nodeString)) continue;
                NodeId nodeId = new NodeId(nodeString);
                DataValue value = _session.ReadValue(nodeId);
                string quality = StatusCode.IsGood(value.StatusCode) ? "Good" : "Bad";
                double numeric = 0;
                if (value.Value != null)
                    double.TryParse(Convert.ToString(value.Value, System.Globalization.CultureInfo.InvariantCulture),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out numeric);

                string pointName = ExtractPointName(nodeString);
                string unit = "";
                if (device.Units != null) device.Units.TryGetValue(pointName, out unit);

                points.Add(new TelemetryPoint
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    PointName = pointName,
                    Value = numeric,
                    Unit = unit ?? "",
                    Quality = quality,
                    TimestampUtc = now
                });
            }
            return points;
        }

        private static string ExtractPointName(string nodeId)
        {
            int idx = nodeId.LastIndexOf('=');
            return idx >= 0 && idx < nodeId.Length - 1 ? nodeId.Substring(idx + 1) : nodeId;
        }

        public void Close()
        {
            if (_session != null)
            {
                try { _session.Close(); } catch (Exception) { }
                _session.Dispose();
                _session = null;
            }
        }

        public void Dispose() { Close(); }
    }
}
