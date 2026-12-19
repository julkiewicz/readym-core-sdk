using Friflo.Engine.ECS;
using ReadyM.Api.Idents;

namespace ReadyM.Api.Multiplayer.Interop;

/// <exclude/>
public delegate void TickSystemsDelegate(float deltaTime, float totalTime);

/// <exclude/>
///<remarks>
/// Called by the host right after it creates an entity, so the mod can run <c>INativeInit.Init</c> for its own components.
/// </remarks>
public delegate void PostCreateEntityInitDelegate(RawEntity entity, byte local);

/// <exclude/>
///<remarks>
/// Called by the host just before it deletes an entity, so the mod can run what its shapes asked to
/// run as one goes. Unlike creation, this runs for every entity, replicated ones included.
/// </remarks>
public delegate void EntityDeletedDelegate(RawEntity entity);

/// <exclude/>
///<remarks>
/// Called by the host to run the mods' World seeders on the new World entity. Each seeder that throws is logged by the
/// mod side, and the next one runs.
/// </remarks>
public delegate void SeedWorldDelegate(RawEntity world);

/// <exclude/>
///<remarks>Called by the host to run the mods' Dimension seeders on a new dimension's scope entity, as the World ones run.</remarks>
public delegate void SeedDimensionDelegate(DimensionId dimension, RawEntity scope);

/// <exclude/>
///<remarks>Called by the host to run the mods' Area seeders on a new area's scope entity, as the World ones run.</remarks>
public delegate void SeedAreaDelegate(AreaId area, RawEntity scope);

/// <exclude/>
///<remarks>Called by the host to run the mods' Cell seeders on a new cell's scope entity, as the World ones run.</remarks>
public delegate void SeedCellDelegate(FullCellId cell, RawEntity scope);
