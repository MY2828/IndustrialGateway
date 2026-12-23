using System.Collections.Generic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using IndustrialGateway.BLL.Services;
using IndustrialGateway.Model.Entities;

var facade = ReadOnlyTelemetryFacade.Create();

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health", () => facade.GetHealth());

app.MapGet("/api/devices", () =>
{
    IList<DeviceConfig> devices = facade.GetDevices();
    return Results.Ok(devices);
});

app.MapGet("/api/telemetry/latest", () =>
{
    IList<TelemetryPoint> points = facade.GetLatest();
    return Results.Ok(points);
});

app.MapGet("/api/telemetry/history", (string deviceId = null, int top = 100, int recentMinutes = 60) =>
{
    IList<TelemetryRecord> records = facade.QueryHistory(deviceId, top, recentMinutes);
    return Results.Ok(records);
});

app.Run();
