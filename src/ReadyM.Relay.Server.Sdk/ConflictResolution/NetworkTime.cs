using System.Runtime.InteropServices;
using ReadyM.Api.Multiplayer.ConflictResolution;
using ReadyM.Api.Multiplayer.Interop;

namespace ReadyM.Relay.Server.Sdk.ConflictResolution;

/// <summary>The managed twin of the relay's ServerNetworkTime: built empty, bound in bind step BindNetworkTime.</summary>
internal class NetworkTime : INetworkTime
{
    /// <summary>What it calls on the AOT side: ServerNetworkTime's member of the same name.</summary>
    public struct NativeBinding
    {
        public required IntPtr GetCurrentTime;   // GetCurrentTimeDelegate
    }

    // Null until Bind
    private GetCurrentTimeDelegate? _getCurrentTime;

    /// <summary>Bind step BindNetworkTime: from here GetCurrentTime carries to ServerNetworkTime's.</summary>
    public void Bind(NativeBinding binding)
        => _getCurrentTime = Marshal.GetDelegateForFunctionPointer<GetCurrentTimeDelegate>(binding.GetCurrentTime);

    public uint GetCurrentTime()
        => (_getCurrentTime ?? throw new InvalidOperationException("NetworkTime is bound in BindNetworkTime, and was called before it."))();
}
