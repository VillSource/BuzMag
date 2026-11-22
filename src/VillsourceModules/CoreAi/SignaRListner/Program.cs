using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

var hubUrl = config["SignalR:HubUrl"]
    ?? throw new InvalidOperationException("SignalR:HubUrl is missing in appsettings.json.");
var jwtToken = config["SignalR:JwtToken"]
    ?? throw new InvalidOperationException("SignalR:JwtToken is missing in appsettings.json.");

var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl, options =>
    {
        options.AccessTokenProvider = () => Task.FromResult<string?>(jwtToken);

        // Allow self-signed SSL certificates on localhost during development
        options.HttpMessageHandlerFactory = _ => new HttpClientHandler
        {
#pragma warning disable S4830
            ServerCertificateCustomValidationCallback =
#pragma warning restore S4830
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        options.WebSocketConfiguration = sockets =>
        {
#pragma warning disable S4830
#pragma warning disable CA5359
            sockets.RemoteCertificateValidationCallback = (_, _, _, _) => true;
#pragma warning restore CA5359
#pragma warning restore S4830
        };
    })
    .WithAutomaticReconnect()
    .Build();

connection.On<JsonElement>("ping", payload =>
{
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] PresenceChanged: {payload.GetRawText()}");
});


connection.On<JsonElement>("chat", payload =>
{
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] PresenceChanged: {payload.GetRawText()}");
});

connection.Closed += error =>
{
    Console.WriteLine($"Connection closed: {error?.Message ?? "normal"}");
    return Task.CompletedTask;
};

connection.Reconnecting += error =>
{
    Console.WriteLine($"Reconnecting: {error?.Message}");
    return Task.CompletedTask;
};

connection.Reconnected += connectionId =>
{
    Console.WriteLine($"Reconnected. ConnectionId: {connectionId}");
    return Task.CompletedTask;
};

Console.WriteLine($"Connecting to {hubUrl}...");
await connection.StartAsync();
Console.WriteLine($"Connected! ConnectionId: {connection.ConnectionId}");
Console.WriteLine("Listening for events... Press Ctrl+C to exit.");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (OperationCanceledException)
{
    // do nothing
}

await connection.StopAsync();