using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GcpDataPipeline.Core.Json.Models;

public class OrderRecord
{
    [Required]
    [JsonPropertyName("order_id")]
    public string OrderId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("customer_id")]
    public string CustomerId { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "USD";

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }
}