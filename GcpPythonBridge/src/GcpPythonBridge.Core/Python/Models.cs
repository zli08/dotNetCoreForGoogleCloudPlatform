using System.Collections.Generic;

namespace GcpPythonBridge.Core.Python;

public class PythonRequest
{
    public string Name { get; set; } = string.Empty;
    public Dictionary<string, object?> Payload { get; set; } = new();
}

public class PythonResponse
{
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, object?> Raw { get; set; } = new();
}