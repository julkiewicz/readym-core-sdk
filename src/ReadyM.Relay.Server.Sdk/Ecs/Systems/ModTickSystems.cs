using Microsoft.Extensions.Logging;
using ReadyM.Api.Interop;
using ReadyM.Api.Multiplayer;
using ReadyM.Api.Multiplayer.ConflictResolution;
using ReadyM.Api.Multiplayer.Interop;

namespace ReadyM.Relay.Server.Sdk.Ecs.Systems;

/// <summary>
/// Ticks every mod system as the server's authoring, so a mod's writes are marked for the owner. The managed twin of
/// the relay's ModTickSystemsProxy, which ServerModSystemsTickSystem runs on the ECS thread.
/// </summary>
internal sealed class ModTickSystems(
    IEnumerable<ModSystemBase> systems,
    INetworkTime netTime,
    IChangeTrackingStore changes,
    ILogger<ModTickSystems> logger) : IDisposable
{
    /// <summary>What the AOT side calls: Tick, its one member.</summary>
    public struct NativeBinding
    {
        public required IntPtr Tick;   // TickSystemsDelegate
    }

    // Keeps the binding's delegate alive while the AOT side holds its pointer
    private readonly PinnedDelegateStore _pinnedDelegates = new(logger);

    private readonly ModSystemBase[] _systems = systems.ToArray();

    /// <summary>Bind step BindModTickSystems's managed end: pins Tick for ModTickSystemsProxy.</summary>
    public NativeBinding CreateNativeBinding() => new()
    {
        Tick = _pinnedDelegates.PinDelegate<TickSystemsDelegate>(Tick),
    };

    /// <summary>Updates every mod system in registration order, each inside the server's authoring context.</summary>
    public void Tick(float deltaTime, float time)
    {
        foreach (var system in _systems)
        {
            // Mod writes are authoritative: auto-marked, so owned-component overrides reach the owner
            using var _ = ComponentWriteContext.EnterServerAuthoring(netTime.GetCurrentTime(), changes);
            system.Update(deltaTime, time);
        }
    }

    public void Dispose() => _pinnedDelegates.Dispose();
}
