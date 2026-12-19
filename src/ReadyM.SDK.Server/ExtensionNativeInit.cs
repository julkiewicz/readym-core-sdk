using Friflo.Engine.ECS;
using Microsoft.Extensions.Logging;
using ReadyM.Api.ECS.Worlds;
using ReadyM.Api.Interop;
using ReadyM.Api.Multiplayer.Interop;
using ReadyM.SDK.Archetypes;
using ReadyM.SDK.Entities;

namespace ReadyM.SDK.Server;

/// <summary>
/// Runs for every entity the AOT side creates: native inits, and for a local one the create handlers. The managed twin
/// of the relay's ExtensionNativeInitProxy, which ArchetypeRegistry runs on the ECS thread.
/// </summary>
internal sealed class ExtensionNativeInit(IEntityApi api, EntityHandlerRegistry handlers, IComponentsById components,
    ILogger<ExtensionNativeInit> logger) : IExtensionNativeInit, IDisposable
{
    /// <summary>What the AOT side calls: Run, its one member.</summary>
    public struct NativeBinding
    {
        public required IntPtr Run;   // PostCreateEntityInitDelegate
    }

    // Keeps the binding's delegate alive while the AOT side holds its pointer
    private readonly PinnedDelegateStore _pinnedDelegates = new(logger);

    /// <summary>Bind step BindExtensionNativeInit's managed end: pins Run for ExtensionNativeInitProxy.</summary>
    public NativeBinding CreateNativeBinding() => new()
    {
        Run = _pinnedDelegates.PinDelegate<PostCreateEntityInitDelegate>((entity, local) =>
        {
            try
            {
                Run(entity, local != 0);
            }
            catch (Exception e)
            {
                // Throwing would cross the interop border out of the AOT side's entity creation
                logger.LogError(e, "Native init failed for entity {EntityId}", entity.Id);
            }
        }),
    };

    /// <param name="local">False for an entity that was created elsewhere and was replicated here.</param>
    public void Run(RawEntity entity, bool local)
    {
        handlers.InitNativeIfPresent(entity.Id, components);

        // An entity replicated here ran its create handlers where it was created
        if (local)
            handlers.RunCreateHandlers(new EntityHandle(entity, api));
    }

    public void Dispose() => _pinnedDelegates.Dispose();
}
