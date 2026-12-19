using Friflo.Engine.ECS;

namespace ReadyM.Api.ECS.Worlds;

/// <summary>What the SDK runs on every entity the AOT side creates; the managed twin and its proxy both implement it.</summary>
internal interface IExtensionNativeInit
{
    /// <param name="local">False for an entity created elsewhere and replicated here.</param>
    void Run(RawEntity entity, bool local);
}
