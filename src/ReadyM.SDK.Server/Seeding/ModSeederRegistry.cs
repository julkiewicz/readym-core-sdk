using Friflo.Engine.ECS;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;
using ReadyM.Api.Interop;
using ReadyM.Api.Multiplayer;
using ReadyM.Api.Multiplayer.ConflictResolution;
using ReadyM.Api.Multiplayer.Interop;
using ReadyM.Relay.Server.Sdk.Interop;
using ReadyM.SDK.Archetypes;
using ReadyM.SDK.Archetypes.Core;
using ReadyM.SDK.Entities;

namespace ReadyM.SDK.Server.Seeding;

/// <summary>
/// The mods' seeders, run kind by kind in registration order, and the managed twin of the relay's
/// ModSeederRegistryProxy: each Seed member carries from the same-named member there, on the game thread, inside the
/// scope's creation. DI hands each interface's seeders over in registration order, which is the mods' load order and,
/// within one assembly, the ordinal order of the services' full names.
/// </summary>
internal sealed class ModSeederRegistry : IDisposable
{
    /// <summary>What the AOT side calls: one Seed member per scope kind.</summary>
    public struct NativeBinding
    {
        public required IntPtr SeedWorld;       // SeedWorldDelegate
        public required IntPtr SeedDimension;   // SeedDimensionDelegate
        public required IntPtr SeedArea;        // SeedAreaDelegate
        public required IntPtr SeedCell;        // SeedCellDelegate
    }

    private readonly IEntityApi _api;
    private readonly INetworkTime _netTime;
    private readonly IChangeTrackingStore _changes;
    private readonly ILogger _logger;
    private readonly IWorldSeeder[] _worldSeeders;
    private readonly IDimensionSeeder[] _dimensionSeeders;
    private readonly IAreaSeeder[] _areaSeeders;
    private readonly ICellSeeder[] _cellSeeders;

    // Keeps the binding's delegates alive while the AOT side holds their pointers
    private readonly PinnedDelegateStore _pinnedDelegates;

    /// <summary>Resolved in bind step BindModSeederRegistry, with the [Service]s registered under the seeder interfaces.</summary>
    public ModSeederRegistry(
        IEnumerable<IWorldSeeder> worldSeeders,
        IEnumerable<IDimensionSeeder> dimensionSeeders,
        IEnumerable<IAreaSeeder> areaSeeders,
        IEnumerable<ICellSeeder> cellSeeders,
        IEntityApi api,
        INetworkTime netTime,
        IChangeTrackingStore changes,
        ILogger logger)
    {
        _api = api;
        _netTime = netTime;
        _changes = changes;
        _logger = logger;
        _pinnedDelegates = new PinnedDelegateStore(logger);

        _worldSeeders = [.. worldSeeders];
        _dimensionSeeders = [.. dimensionSeeders];
        _areaSeeders = [.. areaSeeders];
        _cellSeeders = [.. cellSeeders];

        LogSeeders(SeederKind.World, _worldSeeders);
        LogSeeders(SeederKind.Dimension, _dimensionSeeders);
        LogSeeders(SeederKind.Area, _areaSeeders);
        LogSeeders(SeederKind.Cell, _cellSeeders);
    }

    /// <summary>Bind step BindModSeederRegistry's managed end: pins each Seed member for ModSeederRegistryProxy.</summary>
    public NativeBinding CreateNativeBinding() => new()
    {
        SeedWorld = _pinnedDelegates.PinDelegate<SeedWorldDelegate>(SeedWorld),
        SeedDimension = _pinnedDelegates.PinDelegate<SeedDimensionDelegate>(SeedDimension),
        SeedArea = _pinnedDelegates.PinDelegate<SeedAreaDelegate>(SeedArea),
        SeedCell = _pinnedDelegates.PinDelegate<SeedCellDelegate>(SeedCell),
    };

    /// <summary>Runs the World seeders on the new World entity; one that throws is logged and the next runs.</summary>
    public void SeedWorld(RawEntity world)
        => Run(SeederKind.World, _worldSeeders, world, static (seeder, handle) => seeder.Seed(Shape<World>(handle)),
            name => _logger.LogDebug("World seeder {Seeder} ran", name));

    /// <summary>Runs the Dimension seeders on a new dimension's scope entity, as <see cref="SeedWorld"/> does.</summary>
    public void SeedDimension(DimensionId dimension, RawEntity scope)
        => Run(SeederKind.Dimension, _dimensionSeeders, scope, static (seeder, handle) => seeder.Seed(Shape<Dimension>(handle)),
            name => _logger.LogDebug("Dimension seeder {Seeder} ran for {Dimension}", name, dimension));

    /// <summary>Runs the Area seeders on a new area's scope entity, as <see cref="SeedWorld"/> does.</summary>
    public void SeedArea(AreaId area, RawEntity scope)
        => Run(SeederKind.Area, _areaSeeders, scope, static (seeder, handle) => seeder.Seed(Shape<Area>(handle)),
            name => _logger.LogDebug("Area seeder {Seeder} ran for {Area}", name, area));

    /// <summary>Runs the Cell seeders on a new cell's scope entity, as <see cref="SeedWorld"/> does.</summary>
    public void SeedCell(FullCellId cell, RawEntity scope)
        => Run(SeederKind.Cell, _cellSeeders, scope, static (seeder, handle) => seeder.Seed(Shape<Cell>(handle)),
            name => _logger.LogDebug("Cell seeder {Seeder} ran for {Cell}", name, cell));

    public void Dispose() => _pinnedDelegates.Dispose();

    /// <summary>
    /// Runs each seeder of one kind in order, each in the server's authoring context, so what it writes is the server's;
    /// <paramref name="ran"/> logs each one that ran, by its name, with its scope's id.
    /// </summary>
    private void Run<TSeeder>(SeederKind kind, TSeeder[] seeders, RawEntity scope, Action<TSeeder, EntityHandle> seed,
        Action<string> ran)
        where TSeeder : class
    {
        var handle = new EntityHandle(scope, _api);

        foreach (var seeder in seeders)
        {
            try
            {
                // Same authoring context as the mod tick
                using var _ = ComponentWriteContext.EnterServerAuthoring(_netTime.GetCurrentTime(), _changes);
                seed(seeder, handle);
                ran(seeder.GetType().FullName!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Kind} seeder {Seeder} failed", kind, seeder.GetType().FullName);
            }
        }
    }

    private void LogSeeders(SeederKind kind, object[] seeders)
    {
        foreach (var seeder in seeders)
            _logger.LogInformation("{Kind} seeder {Seeder}", kind, seeder.GetType().FullName);
    }

    private static T Shape<T>(EntityHandle handle) where T : struct, IArchetypeQueryable => new() { Handle = handle };
}
