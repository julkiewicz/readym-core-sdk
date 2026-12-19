using Friflo.Engine.ECS;

namespace ReadyM.Api.ECS.Worlds;

/// <summary>What the SDK runs before every entity the AOT side deletes; the managed twin and its proxy both implement it.</summary>
internal interface IExtensionNativeDelete
{
    void Run(RawEntity entity);
}
