using Google.Cloud.BigQuery.V2;
using Google.Cloud.Storage.V1;
using GcpDataPipeline.Core.Auth;
using GcpDataPipeline.Core.BigQuery;
using GcpDataPipeline.Core.Configuration;
using GcpDataPipeline.Core.Json;
using GcpDataPipeline.Core.PubSub;
using GcpDataPipeline.Core.Rest;
using GcpDataPipeline.Core.Storage;
using GcpDataPipeline.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

// --- Options ---
builder.Services.Configure<GcpOptions>(
    builder.Configuration.GetSection(GcpOptions.SectionName));
builder.Services.Configure<JsonProcessingOptions>(
    builder.Configuration.GetSection(JsonProcessingOptions.SectionName));

// --- Google clients (singletons) ---
builder.Services.AddSingleton(_ => StorageClient.Create());
builder.Services.AddSingleton(_ => BigQueryClient.Create(
    builder.Configuration["Gcp:ProjectId"]!));

// --- Services ---
builder.Services.AddSingleton<OAuthTokenProvider>();
builder.Services.AddSingleton<GcsStorageService>();
builder.Services.AddSingleton<JsonProcessingService>();
builder.Services.AddSingleton<BigQueryWriterService>();

// --- Pub/Sub and REST services (from the earlier examples) ---
builder.Services.AddHttpClient("GcpRest");
builder.Services.AddSingleton<PubSubPullService>();
builder.Services.AddSingleton<PubSubRestPullService>();
builder.Services.AddSingleton<GcpRestDownloadService>();

// --- Hosted workers ---
builder.Services.AddHostedService<JsonProcessingWorker>();
// builder.Services.AddHostedService<PubSubWorker>(); // enable if you also need the Pub/Sub loop

var host = builder.Build();
await host.RunAsync();