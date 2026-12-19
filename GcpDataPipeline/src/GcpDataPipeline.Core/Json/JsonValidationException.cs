using System.Collections.Generic;
using System;

namespace GcpDataPipeline.Core.Json;

public class JsonValidationException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public JsonValidationException(IReadOnlyList<string> errors)
        : base($"JSON validation failed with {errors.Count} error(s).")
    {
        Errors = errors;
    }
}