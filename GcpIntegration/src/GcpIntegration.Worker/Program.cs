using GcpIntegration.Core.Auth;
using GcpIntegration.Core.Configuration;
using GcpIntegration.Core.PubSub;
using GcpIntegration.Core.Rest;
using GcpIntegration.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services.Configure<GcpOptions>(
    builder.Configuration.GetSection(GcpOptions.SectionName));

builder.Services.AddSingleton<OAuthTokenProvider>();
builder.Services.AddHttpClient("GcpRest");

builder.Services.AddSingleton<PubSubPullService>();
builder.Services.AddSingleton<PubSubRestPullService>();
builder.Services.AddSingleton<GcpRestDownloadService>();

builder.Services.AddHostedService<PubSubWorker>();

var host = builder.Build();
await host.RunAsync();
//will add more content
//may need to add some console output