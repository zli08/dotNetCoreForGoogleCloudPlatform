using System.Threading.Tasks;
using System.Threading;

namespace GcpPythonBridge.Core.Python;

public interface IPythonService
{
    Task<PythonResponse> InvokeAsync(
        PythonRequest request, CancellationToken cancellationToken = default);
}