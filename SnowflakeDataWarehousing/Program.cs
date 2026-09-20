using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SnowflakeDataWarehousing.Configuration;
using SnowflakeDataWarehousing.Data;
using SnowflakeDataWarehousing.Services;

using IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        config.AddEnvironmentVariables();
    })
    .ConfigureServices((context, services) =>
    {
        // Bind Snowflake settings from configuration.
        services.Configure<SnowflakeOptions>(
            context.Configuration.GetSection(SnowflakeOptions.SectionName));

        // Register the ADO.NET-based services.
        services.AddSingleton<BulkLoadService>();
        services.AddSingleton<BatchInsertService>();
        services.AddSingleton<SnowpipeStreamingService>();
        services.AddSingleton<SnowflakeAdoService>();
        services.AddSingleton<SnowflakeAsyncService>();

        // Register the EF Core DbContext.
        services.AddDbContext<SampleDbContext>((sp, options) =>
        {
            // Configuration is handled inside OnConfiguring using SnowflakeOptions.
        });
    })
    .Build();

var adoService = host.Services.GetRequiredService<SnowflakeAdoService>();
var asyncService = host.Services.GetRequiredService<SnowflakeAsyncService>();
var bulkLoad = host.Services.GetRequiredService<BulkLoadService>();
var batchInsert = host.Services.GetRequiredService<BatchInsertService>();

// --- 1. Simple ADO.NET query ---
adoService.ExecuteSimpleQuery("SELECT * FROM your_table LIMIT 10");

// --- 2. Parameterized ADO.NET query ---
var rows = adoService.ExecuteParameterizedQuery(
    "SELECT * FROM your_table WHERE column = @param",
    "some_value");

// --- 3. Async query ---
var asyncRows = await asyncService.QueryAsync("SELECT name FROM customers LIMIT 5");

// --- 4. Bulk load (PUT + COPY INTO) ---
await bulkLoad.BulkLoadAsync(
    localFilePath: @"C:\data\sales.csv",
    targetTable: "MYDB.PUBLIC.SALES");

// --- 5. Batch insert with array bindings ---
await batchInsert.BatchInsertAsync(
    rows: new[] { (1, "Alice"), (2, "Bob"), (3, "Charlie") },
    targetTable: "MYDB.PUBLIC.CUSTOMERS");

// --- 6. EF Core insert ---
using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
    db.MyEntities.Add(new MyEntity { Id = 1, Name = "Sample Entity" });
    await db.SaveChangesAsync();
}

await host.RunAsync();
