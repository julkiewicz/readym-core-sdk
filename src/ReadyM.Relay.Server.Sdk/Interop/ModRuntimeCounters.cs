using Microsoft.Extensions.Logging;
using ReadyM.Api.Interop;

namespace ReadyM.Relay.Server.Sdk.Interop;

/// <summary>
/// The counters of the runtime the mods run in, pinned for the AOT side's metrics sampler, which reads them through
/// ModRuntimeCountersProxy from its own thread.
/// </summary>
internal sealed class ModRuntimeCounters(ILogger<ModRuntimeCounters> logger) : IDisposable
{
    /// <summary>What the AOT side calls: Read, its one member.</summary>
    public struct NativeBinding
    {
        public required IntPtr Read;   // ReadRuntimeCountersDelegate
    }

    // Keeps the binding's delegate alive while the AOT side holds its pointer
    private readonly PinnedDelegateStore _pinnedDelegates = new(logger);

    /// <summary>Bind step BindModRuntimeCounters's managed end: pins the read of this runtime's counters.</summary>
    public unsafe NativeBinding CreateNativeBinding() => new()
    {
        Read = _pinnedDelegates.PinDelegate(new ReadRuntimeCountersDelegate(counters => *counters = RuntimeCounters.Read())),
    };

    public void Dispose() => _pinnedDelegates.Dispose();
}
