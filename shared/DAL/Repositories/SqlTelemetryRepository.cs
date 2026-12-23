using System;
using System.Collections.Generic;
using System.Data;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;
using Microsoft.Data.SqlClient;

namespace IndustrialGateway.DAL.Repositories
{
    /// <summary>
    /// SQL Server 遥测仓储：建表用 DDL，批量写入用 SqlBulkCopy。
    /// </summary>
    public class SqlTelemetryRepository : ITelemetryRepository
    {
        private readonly string _connectionString;

        public string ModeName { get { return "SQL Server"; } }

        public SqlTelemetryRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentNullException("connectionString");
            _connectionString = connectionString;
        }

        public void EnsureSchema()
        {
            const string sql = @"
IF OBJECT_ID(N'dbo.TelemetryRecords', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TelemetryRecords
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        DeviceId      NVARCHAR(64)  NOT NULL,
        DeviceName    NVARCHAR(128) NULL,
        PointName     NVARCHAR(128) NOT NULL,
        Value         FLOAT         NOT NULL,
        Unit          NVARCHAR(32)  NULL,
        Quality       NVARCHAR(32)  NOT NULL,
        TimestampUtc  DATETIME2(3)  NOT NULL
    );
    CREATE INDEX IX_Telemetry_Device_Time ON dbo.TelemetryRecords(DeviceId, TimestampUtc DESC);
END";
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void SaveBatch(IList<TelemetryRecord> records)
        {
            if (records == null || records.Count == 0) return;

            using (var table = new DataTable("TelemetryRecords"))
            {
                table.Columns.Add("DeviceId", typeof(string));
                table.Columns.Add("DeviceName", typeof(string));
                table.Columns.Add("PointName", typeof(string));
                table.Columns.Add("Value", typeof(double));
                table.Columns.Add("Unit", typeof(string));
                table.Columns.Add("Quality", typeof(string));
                table.Columns.Add("TimestampUtc", typeof(DateTime));

                foreach (var r in records)
                {
                    table.Rows.Add(r.DeviceId, r.DeviceName, r.PointName,
                        r.Value, r.Unit, r.Quality, r.TimestampUtc);
                }

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var bulk = new SqlBulkCopy(conn))
                    {
                        bulk.DestinationTableName = "dbo.TelemetryRecords";
                        bulk.ColumnMappings.Add("DeviceId", "DeviceId");
                        bulk.ColumnMappings.Add("DeviceName", "DeviceName");
                        bulk.ColumnMappings.Add("PointName", "PointName");
                        bulk.ColumnMappings.Add("Value", "Value");
                        bulk.ColumnMappings.Add("Unit", "Unit");
                        bulk.ColumnMappings.Add("Quality", "Quality");
                        bulk.ColumnMappings.Add("TimestampUtc", "TimestampUtc");
                        bulk.WriteToServer(table);
                    }
                }
            }
        }

        public IList<TelemetryRecord> Query(string deviceId, DateTime fromUtc, DateTime toUtc, int top)
        {
            if (top <= 0) top = 100;
            if (top > 5000) top = 5000;

            const string sql = @"
SELECT TOP (@top) Id, DeviceId, DeviceName, PointName, Value, Unit, Quality, TimestampUtc
FROM dbo.TelemetryRecords
WHERE (@deviceId IS NULL OR DeviceId = @deviceId)
  AND TimestampUtc >= @fromUtc AND TimestampUtc <= @toUtc
ORDER BY TimestampUtc DESC";

            var result = new List<TelemetryRecord>();
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@top", top);
                cmd.Parameters.AddWithValue("@deviceId", string.IsNullOrEmpty(deviceId) ? (object)DBNull.Value : deviceId);
                cmd.Parameters.AddWithValue("@fromUtc", fromUtc);
                cmd.Parameters.AddWithValue("@toUtc", toUtc);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(new TelemetryRecord
                        {
                            Id = reader.GetInt64(0),
                            DeviceId = reader.GetString(1),
                            DeviceName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            PointName = reader.GetString(3),
                            Value = reader.GetDouble(4),
                            Unit = reader.IsDBNull(5) ? "" : reader.GetString(5),
                            Quality = reader.GetString(6),
                            TimestampUtc = reader.GetDateTime(7)
                        });
                    }
                }
            }
            return result;
        }
    }
}
