using GcpPythonBridge.Core.Auth;
using GcpPythonBridge.Core.Configuration;
using GcpPythonBridge.Core.Python;
using GcpPythonBridge.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

// --- Options ---
builder.Services.Configure<GcpOptions>(
    builder.Configuration.GetSection(GcpOptions.SectionName));
builder.Services.Configure<PythonServiceOptions>(
    builder.Configuration.GetSection(PythonServiceOptions.SectionName));

// --- Auth ---
builder.Services.AddSingleton<IdTokenProvider>();

// --- Python service as a typed HttpClient ---
builder.Services.AddHttpClient<IPythonService, PythonService>((sp, client) =>
{
    var opts = sp.GetRequiredService<
        Microsoft.Extensions.Options.IOptions<PythonServiceOptions>>().Value;

    client.Timeout = TimeSpan.FromSeconds(
        opts.TimeoutSeconds > 0 ? opts.TimeoutSeconds : 100);
});

// --- Hosted worker ---
builder.Services.AddHostedService<PythonInvocationWorker>();

var host = builder.Build();
await host.RunAsync();