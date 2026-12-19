using Friflo.Engine.ECS;
using Microsoft.Extensions.Logging;
using ReadyM.Api.ECS.Worlds;
using ReadyM.Api.Interop;
using ReadyM.Api.Multiplayer.Interop;
using ReadyM.SDK.Archetypes;
using ReadyM.SDK.Entities;

namespace ReadyM.SDK.Server;

/// <summary>
/// Runs the delete handlers for every entity the host is about to delete, whoever asked for it. The managed twin of the
/// relay's ExtensionNativeDeleteProxy, which ArchetypeRegistry runs before every delete, on the ECS thread.
/// </summary>
internal sealed class ExtensionNativeDelete(IEntityApi api, EntityHandlerRegistry handlers, ILogger<ExtensionNativeDelete> logger)
    : IExtensionNativeDelete, IDisposable
{
    /// <summary>What the AOT side calls: Run, its one member.</summary>
    public struct NativeBinding
    {
        public required IntPtr Run;   // EntityDeletedDelegate
    }

    // Keeps the binding's delegate alive while the AOT side holds its pointer
    private readonly PinnedDelegateStore _pinnedDelegates = new(logger);

    /// <summary>Bind step BindExtensionNativeDelete's managed end: pins Run for ExtensionNativeDeleteProxy.</summary>
    public NativeBinding CreateNativeBinding() => new()
    {
        Run = _pinnedDelegates.PinDelegate<EntityDeletedDelegate>(Run),
    };

    public void Run(RawEntity entity) => handlers.Deleting(new EntityHandle(entity, api));

    public void Dispose() => _pinnedDelegates.Dispose();
}
