using Google.Cloud.BigQuery.V2;
using GcpDataPipeline.Core.Configuration;
using GcpDataPipeline.Core.Json.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace GcpDataPipeline.Core.BigQuery;

public class BigQueryWriterService
{
    private readonly BigQueryClient _bq;
    private readonly JsonProcessingOptions _options;
    private readonly ILogger<BigQueryWriterService> _logger;

    public BigQueryWriterService(
        BigQueryClient bq,
        IOptions<JsonProcessingOptions> options,
        ILogger<BigQueryWriterService> logger)
    {
        _bq = bq;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> WriteAsync(
        IEnumerable<OrderRecord> records, CancellationToken cancellationToken)
    {
        // "project.dataset.table" -> project, dataset, table
        var parts = _options.BigQueryTable.Split('.');
        if (parts.Length != 3)
            throw new InvalidOperationException(
                "BigQueryTable must be 'project.dataset.table'.");

        var tableRef = _bq.GetTableReference(parts[0], parts[1], parts[2]);

        var rows = records
            .Select(r => new BigQueryInsertRow
            {
                ["order_id"] = r.OrderId,
                ["customer_id"] = r.CustomerId,
                ["amount"] = (double)r.Amount,
                ["currency"] = r.Currency,
                ["created_at"] = r.CreatedAt.UtcDateTime
            })
            .ToList();

        if (rows.Count == 0) return 0;

        // InsertRowsAsync batches internally; chunk if you want explicit control.
        var inserted = await _bq.InsertRowsAsync(
            tableRef, rows, cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Inserted {Count} rows into {Table}.",
            inserted.Rows.Count(), _options.BigQueryTable);

        return inserted.Rows.Count();
    }
}